using System;
using System.Configuration;
using System.Data.Entity.Core.EntityClient;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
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
                Assert.Ignore(
                    "Requires an explicitly configured disposable registration database.");
            }

            EntityConnectionStringBuilder entity = new EntityConnectionStringBuilder(
                configured.ConnectionString);
            SqlConnectionStringBuilder sql = new SqlConnectionStringBuilder(
                entity.ProviderConnectionString);
            if (!database.StartsWith(DisposablePrefix, StringComparison.Ordinal)
                || !sql.DataSource.StartsWith(
                    @"(localdb)\DominoRegistrationPhase1_", StringComparison.OrdinalIgnoreCase)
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
            // Arrange
            AccountRegistration request = NewRequest();
            (Guid Context, string Code) challenge = PrepareChallenge(request);

            // Act
            PlayerAccount account = new DominoService().Register(
                request, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                DataAccess.Models.Player stored = db.Player.Single(
                    player => player.IdPlayer == account.PlayerId);
                PlayerStats stats = db.PlayerStats.Single(row => row.IdPlayer == account.PlayerId);
                VerificationCode proof = db.VerificationCode.Single(
                    row => row.IdPlayer == account.PlayerId);

                // Assert
                Assert.That((stored.IsBanned,
                    stored.ExpulsionCount, stats.GamesPlayed, proof.IsUsed,
                    string.IsNullOrWhiteSpace(account.SessionKey)),
                    Is.EqualTo((false, 0, 0, true, false)));
            }
        }

        [Test]
        public void Register_ConcurrentSameCode_ConsumesOnlyOnce()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            (Guid Context, string Code) challenge = PrepareChallenge(request);

            RegistrationIssue? RegisterFirst()
            {
                return TryRegister(request, challenge.Context, challenge.Code);
            }

            RegistrationIssue? RegisterSecond()
            {
                return TryRegister(request, challenge.Context, challenge.Code);
            }

            // Act
            RegistrationIssue?[] results = Task.WhenAll(
                Task.Run(RegisterFirst),
                Task.Run(RegisterSecond))
                .GetAwaiter().GetResult();

            // Assert
            Assert.That(results, Is.EquivalentTo(new RegistrationIssue?[]
                { null, RegistrationIssue.VerificationUnavailable }));
        }

        [Test]
        public void Register_ConcurrentSameUsername_ReturnsOneDuplicate()
        {
            // Arrange
            AccountRegistration first = NewRequest();
            AccountRegistration second = NewRequest(username: first.Username);
            (Guid Context, string Code) firstChallenge = PrepareChallenge(first);
            (Guid Context, string Code) secondChallenge = PrepareChallenge(second);

            RegistrationIssue? RegisterFirst()
            {
                return TryRegister(first, firstChallenge.Context, firstChallenge.Code);
            }

            RegistrationIssue? RegisterSecond()
            {
                return TryRegister(second, secondChallenge.Context, secondChallenge.Code);
            }

            // Act
            RegistrationIssue?[] results = Task.WhenAll(
                Task.Run(RegisterFirst),
                Task.Run(RegisterSecond))
                .GetAwaiter().GetResult();

            // Assert
            Assert.That(results, Is.EquivalentTo(new RegistrationIssue?[]
                { null, RegistrationIssue.UsernameAlreadyExists }));
        }

        [Test]
        public void Register_ActiveEmail_ReportsDuplicateAndKeepsProofUnconsumed()
        {
            // Arrange
            AccountRegistration first = NewRequest();
            (Guid Context, string Code) firstChallenge = PrepareChallenge(first);
            new RegistrationController().Register(
                first, firstChallenge.Context, firstChallenge.Code);
            AccountRegistration duplicate = NewRequest(email: first.Email);
            (Guid Context, string Code) challenge = PrepareChallenge(duplicate);

            // Act
            RegistrationIssue? result = TryRegister(duplicate, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                bool wasConsumed = db.VerificationCode.Single(
                    row => row.VerificationContext == challenge.Context).IsUsed;

                // Assert
                Assert.That((result, wasConsumed),
                    Is.EqualTo(((RegistrationIssue?)RegistrationIssue.EmailAlreadyExists, false)));
            }
        }

        [Test]
        public void Register_DeletedAccountEmail_IsReusableAndResolvesToNewAccount()
        {
            // Arrange
            AccountRegistration first = NewRequest();
            (Guid Context, string Code) firstChallenge = PrepareChallenge(first);
            PlayerAccount original = new RegistrationController().Register(
                first, firstChallenge.Context, firstChallenge.Code);
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                new PlayerRepository(db).SoftDelete(original.PlayerId);
                db.SaveChanges();
            }

            AccountRegistration duplicate = NewRequest(username: first.Username);
            (Guid Context, string Code) duplicateChallenge = PrepareChallenge(duplicate);
            RegistrationIssue? duplicateIssue = TryRegister(
                duplicate, duplicateChallenge.Context, duplicateChallenge.Code);
            AccountRegistration replacement = NewRequest(email: first.Email);
            (Guid Context, string Code) challenge = PrepareChallenge(replacement);

            // Act
            PlayerAccount current = new RegistrationController().Register(
                replacement, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                DataAccess.Models.Player loginAccount = new PlayerRepository(db)
                    .GetByUsernameOrEmail(first.Email);

                // Assert
                Assert.That((duplicateIssue, loginAccount.IdPlayer),
                    Is.EqualTo(((RegistrationIssue?)RegistrationIssue.UsernameAlreadyExists,
                        current.PlayerId)));
            }
        }

        [Test]
        public void Register_ConcurrentWrongCodes_CapsPersistedAttemptsAtThree()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            (Guid Context, string Code) challenge = PrepareChallenge(request);
            char firstDigit = challenge.Code[0] == '0' ? '1' : '0';
            string wrongCode = firstDigit + challenge.Code.Substring(1);

            Task<RegistrationIssue?> StartRegistration(int attempt)
            {
                return Task.Run(RegisterWithCode);
            }

            RegistrationIssue? RegisterWithCode()
            {
                return TryRegister(request, challenge.Context, wrongCode);
            }

            // Act
            Task.WhenAll(Enumerable.Range(0, 4).Select(StartRegistration))
                .GetAwaiter().GetResult();
            RegistrationIssue? correct = TryRegister(request, challenge.Context, challenge.Code);

            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                int attempts = db.VerificationCode.Single(
                    row => row.TargetEmail == request.Email).AttemptCount;

                // Assert
                Assert.That((correct, attempts),
                    Is.EqualTo(((RegistrationIssue?)RegistrationIssue.VerificationAttemptsExhausted,
                        3)));
            }
        }

        [Test]
        public void Register_StatsInsertFails_RollsBackAndAllowsExplicitRetry()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            (Guid Context, string Code) challenge = PrepareChallenge(request);
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                db.Database.ExecuteSqlCommand(
                    "ALTER TABLE dbo.PlayerStats WITH NOCHECK ADD CONSTRAINT "
                    + RejectStatsConstraint + " CHECK (GamesPlayed < 0)");
                try
                {

                    // Act
                    void RegisterWithCode()
                    {
                        new RegistrationController()
                            .Register(request, challenge.Context, challenge.Code);
                    }

                    // Assert
                    Assert.Throws<DbUpdateException>(RegisterWithCode);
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
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            (Guid Context, string Code) proof = PrepareChallenge(
                request, "PasswordRecovery", account.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            AccountController controller = CreateAccountController();

            // Act
            controller.VerifyRecoveryCode(request.Email, proof.Context, proof.Code);

            // Assert
            Assert.That(SessionManager.GetPlayerId(account.SessionKey),
                Is.EqualTo(account.PlayerId));
            controller.RecoverPassword(request.Email, proof.Context, proof.Code, password);

            int ResolvePlayer()
            {
                return SessionManager.GetPlayerId(account.SessionKey);
            }

            Assert.That(ResolvePlayer,
                Throws.TypeOf<System.Collections.Generic.KeyNotFoundException>());
            PlayerAccount login = new DominoService().LoginWithAccount(
                Credentials.ForLogin(request.Email, password));
            Assert.That(login.PlayerId, Is.EqualTo(account.PlayerId));
        }

        [Test]
        public void RecoverPassword_FailedWrite_KeepsSessionAndProof()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            (Guid Context, string Code) proof = PrepareChallenge(
                request, "PasswordRecovery", account.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            AccountController controller = CreateAccountController();

            // Act
            void RecoverPassword()
            {
                controller.RecoverPassword(request.Email, proof.Context, proof.Code, password);
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                context.Database.ExecuteSqlCommand(
                    "ALTER TABLE dbo.Player WITH NOCHECK ADD CONSTRAINT CK_Phase2A_RejectPassword CHECK (PasswordHash = '')");
                try
                {

                    // Assert
                    Assert.Throws<DbUpdateException>(RecoverPassword);
                }
                finally
                {
                    context.Database.ExecuteSqlCommand(
                        "ALTER TABLE dbo.Player DROP CONSTRAINT CK_Phase2A_RejectPassword");
                }
            }

            Assert.That(SessionManager.GetPlayerId(account.SessionKey),
                Is.EqualTo(account.PlayerId));
            Assert.DoesNotThrow(RecoverPassword);
        }

        [Test]
        public void ChangeEmail_ValidCode_ChangesAddressAndInvalidatesPriorRecovery()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            AccountRegistration target = NewRequest();
            (Guid Context, string Code) proof = PrepareChallenge(
                target, "EmailChange", account.PlayerId);
            (Guid Context, string Code) stale = PrepareChallenge(
                request, "PasswordRecovery", account.PlayerId);
            AccountController controller = CreateAccountController();

            // Act
            controller.ChangeEmail(
                account.SessionKey, target.Email, request.Password, proof);

            // Assert
            Assert.That(SessionManager.GetPlayerId(account.SessionKey),
                Is.EqualTo(account.PlayerId));

            void RecoverPassword()
            {
                controller.RecoverPassword(
                    request.Email, stale.Context, stale.Code, target.Password);
            }

            Assert.That(RecoverPassword,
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
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            (Guid Context, string Code) stale = PrepareChallenge(
                request, "PasswordRecovery", account.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            AccountController controller = CreateAccountController();

            // Act
            controller.ChangePassword(account.SessionKey, request.Password, password);

            // Assert
            Assert.That(SessionManager.GetPlayerId(account.SessionKey),
                Is.EqualTo(account.PlayerId));

            void RecoverPassword()
            {
                controller.RecoverPassword(
                    request.Email, stale.Context, stale.Code, request.Password);
            }

            Assert.That(RecoverPassword,
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationUnavailable));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RecoverPassword_IneligibleAccount_RejectsEvenCorrectCode(bool banned)
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            (Guid Context, string Code) proof = PrepareChallenge(
                request, "PasswordRecovery", account.PlayerId);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                DataAccess.Models.Player player = context.Player.Single(
                    row => row.IdPlayer == account.PlayerId);
                player.IsBanned = banned;
                player.IsDeleted = !banned;
                player.DeletedAt = banned ? (DateTime?)null : DateTime.UtcNow;
                context.SaveChanges();
            }

            // Act
            int RequestRecovery()
            {
                return new DominoService().RequestPasswordRecovery(request.Email, Guid.NewGuid());
            }

            // Assert
            Assert.That(RequestRecovery,
                Throws.TypeOf<FaultException<AccountIssue>>()
                    .With.Property("Detail").EqualTo(AccountIssue.PlayerNotFound));

            void RecoverPassword()
            {
                CreateAccountController()
                    .RecoverPassword(request.Email, proof.Context, proof.Code, request.Password);
            }

            Assert.That(RecoverPassword,
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationRequired));
        }

        [Test]
        public void ChangeEmail_RejectsWrongPasswordAndProofFromAnotherPlayer()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            PlayerAccount another = CreateVerifiedAccount(NewRequest());
            AccountRegistration target = NewRequest();
            (Guid Context, string Code) proof = PrepareChallenge(
                target, "EmailChange", another.PlayerId);

            // Act
            int SendChangeCode()
            {
                return CreateAccountController().SendEmailChangeCode(
                    account.SessionKey, target.Email, Guid.NewGuid().ToString("N"), proof.Context);
            }

            // Assert
            Assert.That(SendChangeCode,
                Throws.TypeOf<AccountRuleException>().With.Property("Issue")
                    .EqualTo(AccountIssue.IncorrectCurrentPassword));

            void ChangeEmail()
            {
                CreateAccountController()
                    .ChangeEmail(account.SessionKey,
                        target.Email, request.Password, proof);
            }

            Assert.That(ChangeEmail,
                Throws.TypeOf<RegistrationRuleException>().With.Property("Issue")
                    .EqualTo(RegistrationIssue.VerificationRequired));
        }

        [Test]
        public void ChangeEmail_CompetingRegistration_OnlyOneAccountAcquiresTheAddress()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            AccountRegistration target = NewRequest();
            (Guid Context, string Code) changeProof = PrepareChallenge(
                target, "EmailChange", account.PlayerId);
            (Guid Context, string Code) registrationProof = PrepareChallenge(target);

            RegistrationIssue? RegisterTarget()
            {
                return TryRegister(target, registrationProof.Context, registrationProof.Code);
            }

            // Act
            RegistrationIssue?[] results = Task.WhenAll(
                Task.Run(ChangeEmail),
                Task.Run(RegisterTarget))
                .GetAwaiter().GetResult();

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                PlayerRepository players = new PlayerRepository(context);
                bool originalPreserved = players.GetByEmail(
                    request.Email)?.IdPlayer == account.PlayerId;

                // Assert
                Assert.That((results.Count(result => result == null),
                    results.Count(result => result == RegistrationIssue.EmailAlreadyExists),
                    originalPreserved), Is.EqualTo((1, 1, results[0].HasValue)));
            }

            RegistrationIssue? ChangeEmail()
            {
                try
                {
                    CreateAccountController().ChangeEmail(account.SessionKey, target.Email,
                        request.Password, changeProof);
                    return null;
                }
                catch (RegistrationRuleException ex)
                {
                    return ex.Issue;
                }
            }
        }

        [Test]
        public void RequestPasswordRecovery_AbsentAccount_RejectsBeforeSending()
        {
            // Arrange
            string email = NewRequest().Email;

            // Act
            int RequestRecovery()
            {
                return new DominoService().RequestPasswordRecovery(
                    email, Guid.NewGuid());
            }

            // Assert
            Assert.That(RequestRecovery,
                Throws.TypeOf<FaultException<AccountIssue>>()
                    .With.Property("Detail").EqualTo(AccountIssue.PlayerNotFound));
        }

        [Test]
        public void DeleteAccount_ClearsSocialLinksAndPreservesPlayerStats()
        {
            // Arrange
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

            // Act
            CreateAccountController().DeleteAccount(account.SessionKey, request.Password);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                bool deleted = context.Player.Single(
                    row => row.IdPlayer == account.PlayerId).IsDeleted;
                bool stats = context.PlayerStats.Any(row => row.IdPlayer == account.PlayerId);
                int friends = context.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.Friendship WHERE IdPlayer1 = @p0 OR IdPlayer2 = @p0",
                    account.PlayerId).Single();
                string requestState = context.FriendRequest.Single(
                    row => row.IdReceiver == account.PlayerId).State;
                PlayerPresence presence = SessionManager.GetPresence(account.PlayerId);

                // Assert
                Assert.That((deleted, stats, friends, requestState, presence),
                    Is.EqualTo((true, true, 0, "Cancelled", PlayerPresence.Offline)));
            }
        }

        [Test]
        public async Task DeleteAccount_ConcurrentProfileAndLanguageChanges_PreservesCommittedResults()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            string newName = NewRequest().Username;
            const string NewLanguage = "pt-BR";
            using (ManualResetEventSlim start = new ManualResetEventSlim(false))
            {
                bool ChangeNameAfterSignal()
                {
                    return ChangeAfterSignal(
                        new DominoService(), UpdateName);
                }

                void UpdateName(DominoService service)
                {
                    service.UpdateProfileName(account.SessionKey, newName);
                }

                // Act
                Task<bool> updateProfile = Task.Run(ChangeNameAfterSignal);

                bool ChangeLanguageAfterSignal()
                {
                    return ChangeAfterSignal(
                        new DominoService(), UpdateLanguage);
                }

                void UpdateLanguage(DominoService service)
                {
                    service.ChangePreferredLanguage(account.SessionKey, NewLanguage);
                }

                Task<bool> updateLanguage = Task.Run(ChangeLanguageAfterSignal);

                void DeleteAfterSignal()
                {
                    start.Wait();
                    new DominoService().DeleteAccount(account.SessionKey, request.Password);
                }

                Task delete = Task.Run(DeleteAfterSignal);

                start.Set();
                await Task.WhenAll(updateProfile, updateLanguage, delete);
                string expectedName = await updateProfile ? newName : request.Username;
                string expectedLanguage =
                    await updateLanguage ? NewLanguage : request.PreferredLanguageId;
                using (DominoAllFivesEntities context = new DominoAllFivesEntities())
                {
                    DataAccess.Models.Player stored = context.Player.Single(
                        row => row.IdPlayer == account.PlayerId);

                    // Assert
                    Assert.That((stored.IsDeleted, stored.Username, stored.PreferredLanguageId,
                        SessionManager.GetPresence(account.PlayerId)),
                        Is.EqualTo((true, expectedName, expectedLanguage, PlayerPresence.Offline)));
                }

                bool ChangeAfterSignal(DominoService service, Action<DominoService> change)
                {
                    start.Wait();
                    try
                    {
                        change(service);
                        return true;
                    }
                    catch (FaultException<ProfileIssue> exception) when (exception.Detail
                        == ProfileIssue.PlayerNotFound)
                    {
                        return false;
                    }
                    catch (FaultException<AccountIssue> exception) when (exception.Detail
                        == AccountIssue.PlayerNotFound)
                    {
                        return false;
                    }
                    catch (FaultException<AccessIssue> exception) when (exception.Detail
                        == AccessIssue.SessionRequired)
                    {
                        return false;
                    }
                }
            }
        }

        [Test]
        public async Task RecoverPassword_ConcurrentLoginWithNewPassword_LeavesReplacementActive()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount original = CreateVerifiedAccount(request);
            (Guid Context, string Code) proof = PrepareChallenge(
                request, "PasswordRecovery", original.PlayerId);
            string password = Guid.NewGuid().ToString("N") + "Aa1!";
            using (ManualResetEventSlim start = new ManualResetEventSlim(false))
            {
                void RecoverAfterSignal()
                {
                    start.Wait();
                    CreateAccountController().RecoverPassword(
                        request.Email, proof.Context, proof.Code, password);
                }

                // Act
                Task recover = Task.Run(RecoverAfterSignal);

                AccountIssue? LoginAfterStart()
                {
                    start.Wait();
                    return TryLogin(request.Username, password);
                }

                Task<AccountIssue?> login = Task.Run(LoginAfterStart);

                try
                {
                    start.Set();
                    await Task.WhenAll(recover, login);
                    AccountIssue? firstLogin = await login;
                    AccountIssue? postRecoveryLogin = TryLogin(request.Email, password);
                    bool oneLoginSucceeded = firstLogin == null
                        ? postRecoveryLogin == AccountIssue.ActiveSession
                        : postRecoveryLogin == null
                            && (firstLogin == AccountIssue.InvalidCredentials
                            || firstLogin == AccountIssue.ActiveSession);

                    // Assert
                    Assert.That((oneLoginSucceeded, SessionManager.IsActive(original.SessionKey),
                        SessionManager.GetPresence(original.PlayerId)),
                            Is.EqualTo((true, false, PlayerPresence.Online)));
                }
                finally
                {
                    SessionManager.RemovePlayerSession(original.PlayerId);
                }
            }
        }

        [Test]
        public void LoginWithAccount_RegisteredPlayerAuthenticatesAfterLogout()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount registered = CreateVerifiedAccount(request);
            DominoService service = new DominoService();
            AccountIssue? duplicate = TryLogin(request.Username, request.Password);
            service.Logout(registered.SessionKey);

            // Act
            PlayerAccount login = service.LoginWithAccount(
                Credentials.ForLogin(request.Email, request.Password));
            try
            {

                // Assert
                Assert.That((duplicate, login.PlayerId, SessionManager.GetPresence(login.PlayerId),
                    SessionManager.IsActive(registered.SessionKey)),
                    Is.EqualTo(((AccountIssue?)AccountIssue.ActiveSession, registered.PlayerId,
                        PlayerPresence.Online, false)));
            }
            finally
            {
                service.Logout(login.SessionKey);
            }
        }

        [TestCase(true, AccountIssue.Banned)]
        [TestCase(false, AccountIssue.InvalidCredentials)]
        public void LoginWithAccount_DisabledAccount_ReturnsExpectedIssue(
            bool banned, AccountIssue expected)
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                DataAccess.Models.Player player = context.Player.Single(
                    row => row.IdPlayer == account.PlayerId);
                player.IsBanned = banned;
                player.IsDeleted = !banned;
                player.DeletedAt = banned ? (DateTime?)null : DateTime.UtcNow;
                context.SaveChanges();
            }

            // Act
            try
            {

                // Assert
                Assert.That(TryLogin(request.Username, request.Password), Is.EqualTo(expected));
            }
            finally
            {
                SessionManager.RemoveSession(account.SessionKey);
            }
        }

        [Test]
        public async Task LoginWithAccount_ConcurrentCorrectCredentials_IssuesOneSession()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount registered = CreateVerifiedAccount(request);
            SessionManager.RemoveSession(registered.SessionKey);
            using (ManualResetEventSlim start = new ManualResetEventSlim(false))
            {
                AccountIssue? LoginByName()
                {
                    return LoginAfterSignal(request.Username);
                }

                // Act
                Task<AccountIssue?> first = Task.Run(LoginByName);

                AccountIssue? LoginByEmail()
                {
                    return LoginAfterSignal(request.Email);
                }

                Task<AccountIssue?> second = Task.Run(LoginByEmail);
                try
                {
                    start.Set();

                    // Assert
                    Assert.That(await Task.WhenAll(first, second),
                        Is.EquivalentTo(new AccountIssue?[] { null, AccountIssue.ActiveSession }));
                }
                finally
                {
                    SessionManager.RemovePlayerSession(registered.PlayerId);
                }

                AccountIssue? LoginAfterSignal(string identifier)
                {
                    start.Wait();
                    return TryLogin(identifier, request.Password);
                }
            }
        }

        [Test]
        public async Task RenewSession_OneClientStopsHeartbeat_OnlyAbandonedSessionAllowsReplacement()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            AccountRegistration connectedRequest = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            PlayerAccount connected = CreateVerifiedAccount(connectedRequest);
            try
            {
                AccountIssue? active = TryLogin(request.Username, request.Password);

                // Act
                await Task.Delay(TimeSpan.FromSeconds(24));
                new DominoService().RenewSession(connected.SessionKey);
                await Task.Delay(TimeSpan.FromSeconds(22));
                PlayerPresence offline = SessionManager.GetPresence(account.PlayerId);
                AccountIssue? afterDisconnect = TryLogin(request.Email, request.Password);
                AccountIssue? afterHeartbeat = TryLogin(
                    connectedRequest.Email, connectedRequest.Password);

                // Assert
                Assert.That((active, offline,
                    afterDisconnect, SessionManager.IsActive(account.SessionKey),
                    SessionManager.GetPresence(account.PlayerId), afterHeartbeat),
                    Is.EqualTo(((AccountIssue?)AccountIssue.ActiveSession, PlayerPresence.Offline,
                        (AccountIssue?)null, false,
                            PlayerPresence.Online, (AccountIssue?)AccountIssue.ActiveSession)));
            }
            finally
            {
                SessionManager.RemovePlayerSession(account.PlayerId);
                SessionManager.RemoveSession(connected.SessionKey);
            }
        }

        [Test]
        public async Task LoginWithAccount_FiveWrongAttemptsAcrossAliases_BlocksForOneMinute()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount registered = CreateVerifiedAccount(request);
            const string WrongPassword = "incorrect-password";
            try
            {

                // Act
                AccountIssue?[] wrongAttempts =
                {
                    TryLogin(request.Email, WrongPassword),
                    TryLogin(request.Username, WrongPassword),
                    TryLogin(request.Email.ToUpperInvariant(), WrongPassword),
                    TryLogin(request.Username.ToUpperInvariant(), WrongPassword),
                    TryLogin(" " + request.Email + " ", WrongPassword)
                };
                bool originalStillActive = SessionManager.IsActive(registered.SessionKey);
                SessionManager.RemoveSession(registered.SessionKey);
                AccountIssue? blocked = TryLogin(request.Username, request.Password);
                await Task.Delay(TimeSpan.FromSeconds(60));
                AccountIssue? afterWaiting = TryLogin(request.Email, request.Password);
                bool exactSequence = wrongAttempts.SequenceEqual(new AccountIssue?[]
                {
                    AccountIssue.InvalidCredentials,
                        AccountIssue.InvalidCredentials, AccountIssue.InvalidCredentials,
                    AccountIssue.InvalidCredentials, AccountIssue.LoginTemporarilyBlocked
                });

                // Assert
                Assert.That((exactSequence,
                    originalStillActive, blocked, afterWaiting), Is.EqualTo((true,
                    true, (AccountIssue?)AccountIssue.LoginTemporarilyBlocked,
                        (AccountIssue?)null)));
            }
            finally
            {
                SessionManager.RemovePlayerSession(registered.PlayerId);
            }
        }

        [Test]
        public async Task LoginWithAccount_ConcurrentWrongAttempts_CorrectLoginResetsCounter()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            SessionManager.RemoveSession(account.SessionKey);
            const string WrongPassword = "incorrect-password";
            try
            {
                Task<AccountIssue?> StartEmailLogin(int index)
                {
                    return Task.Run(LoginByEmail);
                }

                AccountIssue? LoginByEmail()
                {
                    return TryLogin(request.Email, WrongPassword);
                }

                // Act
                AccountIssue?[] firstFailures = await Task.WhenAll(
                    Enumerable.Range(0, 4).Select(StartEmailLogin));
                AccountIssue? success = TryLogin(request.Username, request.Password);

                Task<AccountIssue?> StartUsernameLogin(int index)
                {
                    return Task.Run(LoginByName);
                }

                AccountIssue? LoginByName()
                {
                    return TryLogin(request.Username, WrongPassword);
                }

                AccountIssue?[] secondFailures = await Task.WhenAll(
                    Enumerable.Range(0, 4).Select(StartUsernameLogin));
                AccountIssue? fifthAfterSuccess = TryLogin(request.Email, WrongPassword);
                bool active = SessionManager.GetPresence(account.PlayerId) == PlayerPresence.Online;
                bool allInitialFailures = firstFailures.Concat(secondFailures)
                    .All(issue => issue == AccountIssue.InvalidCredentials);

                // Assert
                Assert.That((allInitialFailures, success, fifthAfterSuccess, active), Is.EqualTo((
                    true, (AccountIssue?)null,
                        (AccountIssue?)AccountIssue.LoginTemporarilyBlocked, true)));
            }
            finally
            {
                SessionManager.RemovePlayerSession(account.PlayerId);
            }
        }

        [Test]
        public void LoginAsGuest_TemporaryIdentity_DoesNotInsertAccount()
        {
            // Arrange
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                int before = context.Player.Count();
                DominoService service = new DominoService();

                // Act
                GuestSession guest = service.LoginAsGuest();
                try
                {

                    // Assert
                    Assert.That((context.Player.Count(), SessionManager.IsGuest(guest.SessionKey)),
                        Is.EqualTo((before, true)));
                }
                finally
                {
                    service.Logout(guest.SessionKey);
                }
            }
        }

        [Test]
        public void LoginWithAccount_UnknownIdentifierAndIncorrectCredentials_ReturnSameIssues()
        {
            // Arrange
            AccountRegistration request = NewRequest();
            AccountRegistration unknown = NewRequest();
            PlayerAccount account = CreateVerifiedAccount(request);
            const string WrongPassword = "incorrect-password";
            try
            {
                string[] knownIdentifiers =
                {
                    request.Email, request.Username, request.Email, request.Username, request.Email
                };
                string[] unknownIdentifiers =
                {
                    unknown.Email, unknown.Email.ToUpperInvariant(), unknown.Email,
                    unknown.Email.ToUpperInvariant(), " " + unknown.Email + " "
                };

                AccountIssue? LoginWithWrongPassword(string identifier)
                {
                    return TryLogin(identifier, WrongPassword);
                }

                // Act
                AccountIssue?[] known = knownIdentifiers
                    .Select(LoginWithWrongPassword).ToArray();
                AccountIssue?[] missing = unknownIdentifiers
                    .Select(LoginWithWrongPassword).ToArray();

                // Assert
                Assert.That(missing, Is.EqualTo(known));
            }
            finally
            {
                SessionManager.RemoveSession(account.SessionKey);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RevokeAccountSession_OpenLobbyAndChat_StopsOperationsAndLobbyCallbacks(
            bool deleteAccount)
        {
            // Arrange
            AccountRegistration hostRequest = NewRequest();
            AccountRegistration peerRequest = NewRequest();
            PlayerAccount hostAccount = CreateVerifiedAccount(hostRequest);
            PlayerAccount peerAccount = CreateVerifiedAccount(peerRequest);
            using (LobbyProbe host = new LobbyProbe())
            using (LobbyProbe peer = new LobbyProbe())
            {
                ServiceHost lobbyService = CreateDuplexHost(
                    typeof(LobbyService), typeof(ILobbyService));
                ServiceHost chatService = CreateDuplexHost(
                    typeof(ChatService), typeof(IChatService));
                DuplexChannelFactory<ILobbyService> hostFactory =
                    CreateDuplexFactory<ILobbyService>(lobbyService, host);
                DuplexChannelFactory<ILobbyService> peerFactory =
                    CreateDuplexFactory<ILobbyService>(lobbyService, peer);
                DuplexChannelFactory<IChatService> chatFactory =
                    CreateDuplexFactory<IChatService>(chatService, peer);
                ILobbyService hostChannel = hostFactory.CreateChannel();
                ILobbyService peerChannel = peerFactory.CreateChannel();
                IChatService chatChannel = chatFactory.CreateChannel();
                try
                {
                    hostChannel.OpenLobbySession(hostAccount.SessionKey);
                    peerChannel.OpenLobbySession(peerAccount.SessionKey);
                    chatChannel.OpenChatSession(peerAccount.SessionKey);
                    hostChannel.CreateLobby(new LobbySettings
                    {
                        MaxPlayers = 3,
                        TargetPoints = 100
                    });
                    string lobbyCode = host.WaitForLobbyCode();
                    peerChannel.JoinLobby(lobbyCode);
                    peer.WaitForLobbyCode();

                    // Act
                    DominoService accountService = new DominoService();
                    if (deleteAccount)
                    {
                        accountService.DeleteAccount(peerAccount.SessionKey, peerRequest.Password);
                    }
                    else
                    {
                        (Guid Context, string Code) proof = PrepareChallenge(
                            peerRequest, "PasswordRecovery", peerAccount.PlayerId);
                        accountService.RecoverPassword(peerRequest.Email, proof.Context, proof.Code,
                            Guid.NewGuid().ToString("N") + "Aa1!");
                    }

                    void ReadLobby()
                    {
                        peerChannel.GetLobby(lobbyCode);
                    }

                    AccessIssue? lobbyDenial = ReadAccessIssue(ReadLobby);

                    void SendMessage()
                    {
                        chatChannel.SendMessage(new ChatMessage());
                    }

                    AccessIssue? chatDenial = ReadAccessIssue(SendMessage);
                    hostChannel.CloseLobby();
                    bool deliveredToHost = host.Closed.Wait(TimeSpan.FromSeconds(5));
                    bool deliveredToPeer = peer.Closed.Wait(TimeSpan.FromMilliseconds(500));

                    // Assert
                    Assert.That((lobbyDenial, chatDenial, deliveredToHost, deliveredToPeer,
                        SessionManager.GetPresence(peerAccount.PlayerId)), Is.EqualTo((
                        (AccessIssue?)AccessIssue.SessionRequired,
                            (AccessIssue?)AccessIssue.SessionRequired,
                        true, false, PlayerPresence.Offline)));
                }
                finally
                {
                    ((ICommunicationObject)hostChannel).Abort();
                    ((ICommunicationObject)peerChannel).Abort();
                    ((ICommunicationObject)chatChannel).Abort();
                    hostFactory.Abort();
                    peerFactory.Abort();
                    chatFactory.Abort();
                    lobbyService.Abort();
                    chatService.Abort();
                    SessionManager.RemoveSession(hostAccount.SessionKey);
                    SessionManager.RemoveSession(peerAccount.SessionKey);
                }
            }
        }

        [Test]
        public void KickPlayer_WithTwoRegisteredAccounts_PersistsOnceAndBansOnFifthExpulsion()
        {
            // Arrange
            AccountRegistration hostRequest = NewRequest();
            AccountRegistration peerRequest = NewRequest();
            PlayerAccount hostAccount = CreateVerifiedAccount(hostRequest);
            PlayerAccount peerAccount = CreateVerifiedAccount(peerRequest);
            using (LobbyProbe host = new LobbyProbe())
            {
                ServiceHost service = CreateDuplexHost(typeof(LobbyService), typeof(ILobbyService));
                DuplexChannelFactory<ILobbyService> hostFactory =
                    CreateDuplexFactory<ILobbyService>(service, host);
                ILobbyService hostChannel = hostFactory.CreateChannel();
                try
                {
                    hostChannel.OpenLobbySession(hostAccount.SessionKey);
                    for (int count = 1; count <= 5; count++)
                    {
                        using (LobbyProbe peer = new LobbyProbe())
                        {
                            DuplexChannelFactory<ILobbyService> peerFactory =
                                CreateDuplexFactory<ILobbyService>(service, peer);
                            ILobbyService peerChannel = peerFactory.CreateChannel();
                            try
                            {
                                hostChannel.CreateLobby(new LobbySettings
                                {
                                    MaxPlayers = 2,
                                    TargetPoints = 100
                                });
                                string code = host.WaitForLobbyCode();
                                peerChannel.OpenLobbySession(peerAccount.SessionKey);

                                // Act
                                peerChannel.JoinLobby(code);

                                // Assert
                                Assert.That(peer.WaitForLobbyCode(), Is.EqualTo(code));
                                Assert.That(host.WaitForLobbyCode(), Is.EqualTo(code));
                                Lobby lobby = hostChannel.GetLobby(code);

                                if (count == 1)
                                {
                                    AssertFailedExpulsionPreservesLobby(
                                        hostChannel, lobby, peerAccount.PlayerId);
                                }

                                hostChannel.KickPlayer(lobby.LobbyId, peerAccount.PlayerId);
                                Assert.That(peer.Expulsions.TryTake(
                                    out bool banned, TimeSpan.FromSeconds(5)), Is.True);
                                Assert.That(banned, Is.EqualTo(count == 5));
                                Assert.That(host.WaitForLobbyCode(), Is.EqualTo(code));
                                Assert.That(
                                    hostChannel.GetLobby(code).Participants.Count, Is.EqualTo(1));

                                void ExpelPlayer()
                                {
                                    hostChannel.KickPlayer(lobby.LobbyId, peerAccount.PlayerId);
                                }

                                FaultException<LobbyIssue> duplicate =
                                    Assert.Throws<FaultException<LobbyIssue>>(
                                    ExpelPlayer);
                                Assert.That(
                                    duplicate.Detail, Is.EqualTo(LobbyIssue.PlayerNotInLobby));

                                if (banned)
                                {
                                    void ReadLobby()
                                    {
                                        peerChannel.GetLobby(code);
                                    }

                                    Assert.That(ReadAccessIssue(ReadLobby),
                                        Is.EqualTo(AccessIssue.SessionRequired));
                                    Assert.That(SessionManager.GetPresence(peerAccount.PlayerId),
                                        Is.EqualTo(PlayerPresence.Offline));
                                    Assert.That(TryLogin(peerRequest.Email, peerRequest.Password),
                                        Is.EqualTo(AccountIssue.Banned));
                                }
                                else
                                {
                                    void RejoinLobby()
                                    {
                                        peerChannel.JoinLobby(code);
                                    }

                                    FaultException<LobbyIssue> rejoin =
                                        Assert.Throws<FaultException<LobbyIssue>>(
                                        RejoinLobby);
                                    Assert.That(
                                        rejoin.Detail, Is.EqualTo(LobbyIssue.PlayerExpelled));
                                }

                                using (DominoAllFivesEntities context =
                                    new DominoAllFivesEntities())
                                {
                                    DataAccess.Models.Player stored = new PlayerRepository(
                                        context).GetById(peerAccount.PlayerId);
                                    Assert.That((stored.ExpulsionCount,
                                        stored.IsBanned), Is.EqualTo((count, banned)));
                                }

                                hostChannel.CloseLobby();
                            }
                            finally
                            {
                                ((ICommunicationObject)peerChannel).Abort();
                                peerFactory.Abort();
                            }
                        }
                    }
                }
                finally
                {
                    ((ICommunicationObject)hostChannel).Abort();
                    hostFactory.Abort();
                    service.Abort();
                    SessionManager.RemoveSession(hostAccount.SessionKey);
                    SessionManager.RemoveSession(peerAccount.SessionKey);
                }
            }
        }

        private static void AssertFailedExpulsionPreservesLobby(
            ILobbyService host, Lobby lobby, int playerId)
        {
            const string Constraint = "CK_Phase4A_TestRejectExpulsion";
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                context.Database.ExecuteSqlCommand(
                    $"ALTER TABLE dbo.Player ADD CONSTRAINT {Constraint} CHECK (IdPlayer <> {playerId} OR ExpulsionCount = 0)");
                try
                {
                    void ExpelPlayer()
                    {
                        host.KickPlayer(lobby.LobbyId, playerId);
                    }

                    Assert.Throws<FaultException>(ExpelPlayer);
                    Lobby unchanged = host.GetLobby(lobby.LobbyCode);
                    Assert.That(unchanged.Participants.Count, Is.EqualTo(2));
                    Assert.That(unchanged.KickedPlayers, Is.Empty);
                    Assert.That(
                        new PlayerRepository(context).GetById(playerId).ExpulsionCount, Is.Zero);
                }
                finally
                {
                    context.Database.ExecuteSqlCommand(
                        $"ALTER TABLE dbo.Player DROP CONSTRAINT {Constraint}");
                }
            }
        }

        private static ServiceHost CreateDuplexHost(Type serviceType, Type contractType)
        {
            Uri address = new Uri(
                "net.pipe://localhost/session-revocation/" + Guid.NewGuid().ToString("N"));
            NetNamedPipeBinding binding = new NetNamedPipeBinding(NetNamedPipeSecurityMode.None);
            ServiceHost host = new ServiceHost(serviceType, address);
            host.AddServiceEndpoint(contractType, binding, string.Empty);
            host.Open();
            return host;
        }

        private static DuplexChannelFactory<TChannel> CreateDuplexFactory<TChannel>(
            ServiceHost service, object probe)
        {
            return new DuplexChannelFactory<TChannel>(new InstanceContext(probe),
                new NetNamedPipeBinding(NetNamedPipeSecurityMode.None),
                    service.Description.Endpoints[0].Address);
        }

        private static AccessIssue? ReadAccessIssue(Action operation)
        {
            try
            {
                operation();
                return null;
            }
            catch (FaultException<AccessIssue> exception)
            {
                return exception.Detail;
            }
        }

        private static AccountIssue? TryLogin(string identifier, string password)
        {
            try
            {
                new DominoService().LoginWithAccount(Credentials.ForLogin(identifier, password));
                return null;
            }
            catch (FaultException<AccountIssue> exception)
            {
                return exception.Detail;
            }
        }

        private static AccountController CreateAccountController()
        {
            return new AccountController(NullLogger<AccountController>.Instance);
        }

        private static AccountRegistration NewRequest(string username = null, string email = null)
        {
            string unique = Guid.NewGuid().ToString("N");
            return AccountRegistration.Create(username ?? unique, email ?? unique + "@gmail.com",
                Guid.NewGuid().ToString("N") + "Aa1!", "en-US");
        }

        private static RegistrationIssue? TryRegister(
            AccountRegistration request, Guid context, string code)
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

        private PlayerAccount CreateVerifiedAccount(AccountRegistration request)
        {
            (Guid Context, string Code) proof = PrepareChallenge(request);
            return new DominoService().Register(request, proof.Context, proof.Code);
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

                char ToDigit(byte digit)
                {
                    return (char)('0' + digit % 10);
                }

                code = new string(digits.Select(ToDigit).ToArray());
            }

            string verifierInput = string.Join(
                "\n", purpose, account.Email, context.ToString("N"), code);
            using (HMACSHA256 hmac = new HMACSHA256(_key))
            using (DominoAllFivesEntities db = new DominoAllFivesEntities())
            {
                VerificationCode row = db.VerificationCode
                    .Where(stored => stored.TargetEmail == account.Email)
                    .SingleOrDefault(stored => stored.Purpose == purpose);
                if (row == null)
                {
                    row = db.VerificationCode.Add(new VerificationCode
                    {
                        TargetEmail = account.Email,
                        Purpose = purpose
                    });
                }

                row.VerificationContext = context;
                row.CodeHash = Convert.ToBase64String(
                    hmac.ComputeHash(Encoding.UTF8.GetBytes(verifierInput)));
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

        [CallbackBehavior(UseSynchronizationContext = false)]
        private sealed class LobbyProbe : ILobbyCallback, IChatCallback, IDisposable
        {
            private readonly System.Collections.Concurrent.BlockingCollection<string> _lobbyCodes =
                new System.Collections.Concurrent.BlockingCollection<string>();

            public System.Collections.Concurrent.BlockingCollection<bool> Expulsions { get; } =
                new System.Collections.Concurrent.BlockingCollection<bool>();

            public ManualResetEventSlim Closed { get; } = new ManualResetEventSlim(false);

            public string WaitForLobbyCode()
            {
                string code;
                if (!_lobbyCodes.TryTake(out code, TimeSpan.FromSeconds(5)))
                {
                    throw new TimeoutException("The WCF lobby callback was not received.");
                }

                return code;
            }

            public void OnLobbyChanged(Lobby lobby)
            {
                _lobbyCodes.Add(lobby.LobbyCode);
            }

            public void OnLobbyClosed()
            {
                Closed.Set();
            }

            public void OnPlayerExpelled(bool isBanned)
            {
                Expulsions.Add(isBanned);
            }

            public void OnMatchStarted(int matchId)
            {
            }

            public void OnMessageReceived(ChatMessage message)
            {
            }

            public void Dispose()
            {
                Closed.Dispose();
                Expulsions.Dispose();
                _lobbyCodes.Dispose();
            }
        }
    }
}
