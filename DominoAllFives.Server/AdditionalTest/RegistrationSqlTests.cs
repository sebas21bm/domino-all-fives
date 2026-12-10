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
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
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

        [Test]
        public void RecoverPassword_ValidCode_ChangesPasswordAndRevokesSession()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            var proof = PrepareChallenge(request, "PasswordRecovery", account.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            AccountController controller = CreateAccountController();

            controller.RecoverPassword(request.Email, proof.Context, proof.Code, password);

            Assert.That(() => SessionManager.GetPlayerId(account.SessionKey),
                Throws.TypeOf<System.Collections.Generic.KeyNotFoundException>());
            PlayerAccount login = new DominoService().LoginWithAccount(Credentials.ForLogin(request.Email, password));
            Assert.That(login.PlayerId, Is.EqualTo(account.PlayerId));
        }

        [Test]
        public void RecoverPassword_FailedWrite_KeepsSessionAndProof()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            var proof = PrepareChallenge(request, "PasswordRecovery", account.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            AccountController controller = CreateAccountController();
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                context.Database.ExecuteSqlCommand(
                    "ALTER TABLE dbo.Player WITH NOCHECK ADD CONSTRAINT CK_Phase2A_RejectPassword CHECK (PasswordHash = '')");
                try
                {
                    Assert.Throws<DbUpdateException>(() =>
                        controller.RecoverPassword(request.Email, proof.Context, proof.Code, password));
                }
                finally
                {
                    context.Database.ExecuteSqlCommand("ALTER TABLE dbo.Player DROP CONSTRAINT CK_Phase2A_RejectPassword");
                }
            }

            Assert.That(SessionManager.GetPlayerId(account.SessionKey), Is.EqualTo(account.PlayerId));
            Assert.DoesNotThrow(() => controller.RecoverPassword(request.Email, proof.Context, proof.Code, password));
        }

        [Test]
        public void ChangeEmail_ValidCode_ChangesAddressAndInvalidatesPriorRecovery()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            AccountRegistration target = NewRequest();
            var proof = PrepareChallenge(target, "EmailChange", account.PlayerId);
            var stale = PrepareChallenge(request, "PasswordRecovery", account.PlayerId);
            AccountController controller = CreateAccountController();

            controller.ChangeEmail(account.PlayerId, target.Email, request.Password, proof.Context, proof.Code);

            Assert.That(SessionManager.GetPlayerId(account.SessionKey), Is.EqualTo(account.PlayerId));
            Assert.That(() => controller.RecoverPassword(request.Email, stale.Context, stale.Code, target.Password),
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationRequired));
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                Assert.That(new PlayerRepository(context).GetByEmail(target.Email).IdPlayer,
                    Is.EqualTo(account.PlayerId));
            }
        }

        [Test]
        public void ChangePassword_FromSettings_PreservesSessionAndInvalidatesRecovery()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            var stale = PrepareChallenge(request, "PasswordRecovery", account.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            AccountController controller = CreateAccountController();

            controller.ChangePassword(account.PlayerId, request.Password, password);

            Assert.That(SessionManager.GetPlayerId(account.SessionKey), Is.EqualTo(account.PlayerId));
            Assert.That(() => controller.RecoverPassword(request.Email, stale.Context, stale.Code, request.Password),
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationUnavailable));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RecoverPassword_IneligibleAccount_RejectsEvenCorrectCode(bool banned)
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            var proof = PrepareChallenge(request, "PasswordRecovery", account.PlayerId);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                var player = context.Player.Single(row => row.IdPlayer == account.PlayerId);
                player.IsBanned = banned;
                player.IsDeleted = !banned;
                player.DeletedAt = banned ? (DateTime?)null : DateTime.UtcNow;
                context.SaveChanges();
            }

            Assert.That(() => CreateAccountController()
                .RecoverPassword(request.Email, proof.Context, proof.Code, request.Password),
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationRequired));
        }

        [Test]
        public void ChangeEmail_RejectsWrongPasswordAndProofFromAnotherPlayer()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            PlayerAccount another = CreateVerifiedAccount(NewRequest());
            AccountRegistration target = NewRequest();
            var proof = PrepareChallenge(target, "EmailChange", another.PlayerId);

            Assert.That(() => CreateAccountController().SendEmailChangeCode(
                account.PlayerId, target.Email, Guid.NewGuid().ToString("N"), proof.Context),
                Throws.TypeOf<AccountRuleException>().With.Property("Issue")
                    .EqualTo(AccountIssue.IncorrectCurrentPassword));
            Assert.That(() => CreateAccountController()
                .ChangeEmail(account.PlayerId, target.Email, request.Password, proof.Context, proof.Code),
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationRequired));
        }

        [Test]
        public void ChangeEmail_CompetingRegistration_OnlyOneAccountAcquiresTheAddress()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            AccountRegistration target = NewRequest();
            var changeProof = PrepareChallenge(target, "EmailChange", account.PlayerId);
            var registrationProof = PrepareChallenge(target);

            RegistrationIssue?[] results = Task.WhenAll(
                Task.Run(ChangeEmail),
                Task.Run(() => TryRegister(target, registrationProof.Context, registrationProof.Code)))
                .GetAwaiter().GetResult();

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                PlayerRepository players = new PlayerRepository(context);
                bool originalPreserved = players.GetByEmail(request.Email)?.IdPlayer == account.PlayerId;
                Assert.That((results.Count(result => result == null),
                    results.Count(result => result == RegistrationIssue.EmailAlreadyExists),
                    originalPreserved), Is.EqualTo((1, 1, results[0].HasValue)));
            }

            RegistrationIssue? ChangeEmail()
            {
                try
                {
                    CreateAccountController().ChangeEmail(account.PlayerId, target.Email,
                        request.Password, changeProof.Context, changeProof.Code);
                    return null;
                }
                catch (RegistrationRuleException ex)
                {
                    return ex.Issue;
                }
            }
        }

        [Test]
        public void RequestPasswordRecovery_ExistingAndAbsentAccount_ReturnSameAcknowledgement()
        {
            if (Environment.GetEnvironmentVariable("DOMINO_GMAIL_ADDRESS") != "unconfigured"
                || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOMINO_GMAIL_APP_PASSWORD")))
            {
                Assert.Ignore("Run this test with SMTP explicitly unconfigured in the disposable host.");
            }

            AccountRegistration existing = NewRequest();
            CreateVerifiedAccount(existing);
            DominoService service = new DominoService();

            int eligible = service.RequestPasswordRecovery(existing.Email, Guid.NewGuid());
            int unknown = service.RequestPasswordRecovery(NewRequest().Email, Guid.NewGuid());

            Assert.That((eligible, unknown), Is.EqualTo((120, 120)));
        }

        [Test]
        public void DeleteAccount_ClearsSocialLinksAndPreservesPlayerStats()
        {
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            PlayerAccount peer = CreateVerifiedAccount(NewRequest());
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                context.Database.ExecuteSqlCommand(
                    "INSERT dbo.Friendship (IdPlayer1, IdPlayer2) VALUES (@p0, @p1)",
                    account.PlayerId, peer.PlayerId);
                context.FriendRequest.Add(new FriendRequest
                {
                    IdSender = peer.PlayerId,
                    IdReceiver = account.PlayerId,
                    State = "Pending",
                    Timestamp = DateTime.UtcNow
                });
                context.SaveChanges();
            }

            CreateAccountController().DeleteAccount(account.PlayerId, request.Password);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                bool deleted = context.Player.Single(row => row.IdPlayer == account.PlayerId).IsDeleted;
                bool stats = context.PlayerStats.Any(row => row.IdPlayer == account.PlayerId);
                int friends = context.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.Friendship WHERE IdPlayer1 = @p0 OR IdPlayer2 = @p0",
                    account.PlayerId).Single();
                string requestState = context.FriendRequest.Single(row => row.IdReceiver == account.PlayerId).State;
                Assert.That((deleted, stats, friends, requestState), Is.EqualTo((true, true, 0, "Cancelled")));
            }
        }

        private PlayerAccount CreateVerifiedAccount(AccountRegistration request)
        {
            var proof = PrepareChallenge(request);
            return new DominoService().Register(request, proof.Context, proof.Code);
        }

        private static AccountController CreateAccountController()
        {
            return new AccountController(NullLogger<AccountController>.Instance);
        }

        private (Guid Context, string Code) PrepareChallenge(AccountRegistration account,
            string purpose = RegistrationPurpose, int? playerId = null)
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

            string verifierInput = string.Join("\n", purpose, account.Email, context.ToString("N"), code);
            using (HMACSHA256 hmac = new HMACSHA256(_key))
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                VerificationCode row = db.VerificationCode.SingleOrDefault(
                    stored => stored.TargetEmail == account.Email && stored.Purpose == purpose);
                if (row == null)
                {
                    row = db.VerificationCode.Add(new VerificationCode
                    {
                        TargetEmail = account.Email,
                        Purpose = purpose
                    });
                }

                row.VerificationContext = context;
                row.CodeHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(verifierInput)));
                row.CreatedAt = DateTime.UtcNow;
                row.ExpiresAt = row.CreatedAt.AddMinutes(2);
                row.ResendAfter = row.ExpiresAt;
                row.IsUsed = false;
                row.AttemptCount = 0;
                row.IdPlayer = playerId;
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
