using System;
using System.Configuration;
using System.Data.Entity.Core.EntityClient;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using NUnit.Framework;

namespace DominoAllFives.Server.AdditionalTest
{
    [TestFixture]
    [NonParallelizable]
    public sealed class RegistrationSqlTests
    {
        private const string TestDatabaseVariable = "DOMINO_REGISTRATION_TEST_DATABASE";
        private const string KeyVariable = "DOMINO_VERIFICATION_HMAC_KEY";
        private const string DisposablePrefix = "DominoRegistrationPhase1_";
        private const string RegistrationPurpose = "Registration";
        private const string RejectStatsConstraint = "CK_Phase1_TestRejectStats";
        private string _originalKey;
        private byte[] _key;

        [OneTimeSetUp]
        public void RequireDisposableLocalDatabase()
        {
            string database = Environment.GetEnvironmentVariable(TestDatabaseVariable);
            ConnectionStringSettings configured =
                ConfigurationManager.ConnectionStrings["DominoAllFivesEntities"];
            if (string.IsNullOrWhiteSpace(database) || configured == null)
            {
                Assert.Ignore("Requires an explicitly configured disposable registration database.");
            }

            EntityConnectionStringBuilder entity = new EntityConnectionStringBuilder(configured.ConnectionString);
            SqlConnectionStringBuilder sql = new SqlConnectionStringBuilder(entity.ProviderConnectionString);
            if (!database.StartsWith(DisposablePrefix, StringComparison.Ordinal)
                || !sql.DataSource.StartsWith(@"(localdb)\DominoRegistrationPhase1_", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(sql.InitialCatalog, database, StringComparison.Ordinal)
                || !sql.IntegratedSecurity || !string.IsNullOrEmpty(sql.AttachDBFilename))
            {
                Assert.Fail("The configured SQL database is outside the disposable test instance.");
            }

            _originalKey = Environment.GetEnvironmentVariable(KeyVariable);
            _key = new byte[32];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                random.GetBytes(_key);
            }

            Environment.SetEnvironmentVariable(KeyVariable, Convert.ToBase64String(_key));
        }

        [OneTimeTearDown]
        public void RestoreEnvironment()
        {
            if (_key != null)
            {
                Environment.SetEnvironmentVariable(KeyVariable, _originalKey);
                Array.Clear(_key, 0, _key.Length);
            }
        }

        [Test]
        public void Register_CorrectCode_SavesAccountAndStatsAndConsumesCode()
        {
            AccountRegistration request = NewRequest();
            var challenge = PrepareChallenge(request);

            PlayerAccount account = new DominoService().Register(request, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                DataAccess.Models.Player stored = db.Player.Single(player => player.IdPlayer == account.PlayerId);
                PlayerStats stats = db.PlayerStats.Single(row => row.IdPlayer == account.PlayerId);
                VerificationCode proof = db.VerificationCode.Single(row => row.IdPlayer == account.PlayerId);
                Assert.That((stored.IsBanned, stored.ExpulsionCount, stats.GamesPlayed, proof.IsUsed,
                    string.IsNullOrWhiteSpace(account.SessionKey)),
                    Is.EqualTo((false, 0, 0, true, false)));
            }
        }

        [Test]
        public void Register_ConcurrentSameCode_ConsumesOnlyOnce()
        {
            AccountRegistration request = NewRequest();
            var challenge = PrepareChallenge(request);

            RegistrationIssue?[] results = Task.WhenAll(
                Task.Run(() => TryRegister(request, challenge.Context, challenge.Code)),
                Task.Run(() => TryRegister(request, challenge.Context, challenge.Code)))
                .GetAwaiter().GetResult();

            Assert.That(results, Is.EquivalentTo(new RegistrationIssue?[]
                { null, RegistrationIssue.VerificationUnavailable }));
        }

        [Test]
        public void Register_ConcurrentSameUsername_ReturnsOneDuplicate()
        {
            AccountRegistration first = NewRequest();
            AccountRegistration second = NewRequest(username: first.Username);
            var firstChallenge = PrepareChallenge(first);
            var secondChallenge = PrepareChallenge(second);

            RegistrationIssue?[] results = Task.WhenAll(
                Task.Run(() => TryRegister(first, firstChallenge.Context, firstChallenge.Code)),
                Task.Run(() => TryRegister(second, secondChallenge.Context, secondChallenge.Code)))
                .GetAwaiter().GetResult();

            Assert.That(results, Is.EquivalentTo(new RegistrationIssue?[]
                { null, RegistrationIssue.UsernameAlreadyExists }));
        }

        [Test]
        public void Register_ActiveEmail_ReportsDuplicateAndKeepsProofUnconsumed()
        {
            AccountRegistration first = NewRequest();
            var firstChallenge = PrepareChallenge(first);
            new RegistrationController().Register(first, firstChallenge.Context, firstChallenge.Code);
            AccountRegistration duplicate = NewRequest(email: first.Email);
            var challenge = PrepareChallenge(duplicate);

            RegistrationIssue? result = TryRegister(duplicate, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                bool wasConsumed = db.VerificationCode.Single(
                    row => row.VerificationContext == challenge.Context).IsUsed;
                Assert.That((result, wasConsumed),
                    Is.EqualTo(((RegistrationIssue?)RegistrationIssue.EmailAlreadyExists, false)));
            }
        }

        [Test]
        public void Register_DeletedAccountEmail_IsReusableAndResolvesToNewAccount()
        {
            AccountRegistration first = NewRequest();
            var firstChallenge = PrepareChallenge(first);
            PlayerAccount original = new RegistrationController().Register(
                first, firstChallenge.Context, firstChallenge.Code);
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                new PlayerRepository(db).SoftDelete(original.PlayerId);
                db.SaveChanges();
            }

            AccountRegistration duplicate = NewRequest(username: first.Username);
            var duplicateChallenge = PrepareChallenge(duplicate);
            RegistrationIssue? duplicateIssue = TryRegister(
                duplicate, duplicateChallenge.Context, duplicateChallenge.Code);
            AccountRegistration replacement = NewRequest(email: first.Email);
            var challenge = PrepareChallenge(replacement);
            PlayerAccount current = new RegistrationController().Register(
                replacement, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                DataAccess.Models.Player loginAccount = new PlayerRepository(db)
                    .GetByUsernameOrEmail(first.Email);
                Assert.That((duplicateIssue, loginAccount.IdPlayer),
                    Is.EqualTo(((RegistrationIssue?)RegistrationIssue.UsernameAlreadyExists, current.PlayerId)));
            }
        }

        [Test]
        public void Register_ConcurrentWrongCodes_CapsPersistedAttemptsAtThree()
        {
            AccountRegistration request = NewRequest();
            var challenge = PrepareChallenge(request);
            char firstDigit = challenge.Code[0] == '0' ? '1' : '0';
            string wrongCode = firstDigit + challenge.Code.Substring(1);

            Task.WhenAll(Enumerable.Range(0, 4).Select(attempt =>
                Task.Run(() => TryRegister(request, challenge.Context, wrongCode))))
                .GetAwaiter().GetResult();
            RegistrationIssue? correct = TryRegister(request, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                int attempts = db.VerificationCode.Single(row => row.TargetEmail == request.Email).AttemptCount;
                Assert.That((correct, attempts),
                    Is.EqualTo(((RegistrationIssue?)RegistrationIssue.VerificationAttemptsExhausted, 3)));
            }
        }

        [Test]
        public void Register_StatsInsertFails_RollsBackAndAllowsExplicitRetry()
        {
            AccountRegistration request = NewRequest();
            var challenge = PrepareChallenge(request);
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                db.Database.ExecuteSqlCommand("ALTER TABLE dbo.PlayerStats WITH NOCHECK ADD CONSTRAINT "
                    + RejectStatsConstraint + " CHECK (GamesPlayed < 0)");
                try
                {
                    Assert.Throws<DbUpdateException>(() => new RegistrationController()
                        .Register(request, challenge.Context, challenge.Code));
                }
                finally
                {
                    db.Database.ExecuteSqlCommand("ALTER TABLE dbo.PlayerStats DROP CONSTRAINT "
                        + RejectStatsConstraint);
                }
            }

            Assert.That(TryRegister(request, challenge.Context, challenge.Code), Is.Null);
        }

        private (Guid Context, string Code) PrepareChallenge(AccountRegistration account)
        {
            Guid context = Guid.NewGuid();
            RandomNumberGenerator generator = RandomNumberGenerator.Create();
            string code;
            using (generator)
            {
                byte[] digits = new byte[6];
                generator.GetBytes(digits);
                code = new string(digits.Select(digit => (char)('0' + digit % 10)).ToArray());
            }

            string verifierInput = string.Join("\n", RegistrationPurpose, account.Email, context.ToString("N"), code);
            using (HMACSHA256 hmac = new HMACSHA256(_key))
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                VerificationCode row = db.VerificationCode.SingleOrDefault(
                    stored => stored.TargetEmail == account.Email && stored.Purpose == RegistrationPurpose);
                if (row == null)
                {
                    row = db.VerificationCode.Add(new VerificationCode
                    {
                        TargetEmail = account.Email,
                        Purpose = RegistrationPurpose
                    });
                }

                row.VerificationContext = context;
                row.CodeHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(verifierInput)));
                row.CreatedAt = DateTime.UtcNow;
                row.ExpiresAt = row.CreatedAt.AddMinutes(2);
                row.ResendAfter = row.ExpiresAt;
                row.IsUsed = false;
                row.AttemptCount = 0;
                row.IdPlayer = null;
                db.SaveChanges();
            }

            return (context, code);
        }

        private static AccountRegistration NewRequest(string username = null, string email = null)
        {
            string unique = Guid.NewGuid().ToString("N");
            return AccountRegistration.Create(username ?? unique, email ?? unique + "@gmail.com",
                Guid.NewGuid().ToString("N") + "Aa1!", "en-US");
        }

        private static RegistrationIssue? TryRegister(AccountRegistration request, Guid context, string code)
        {
            try
            {
                new RegistrationController().Register(request, context, code);
                return null;
            }
            catch (RegistrationRuleException ex)
            {
                return ex.Issue;
            }
        }
    }
}
