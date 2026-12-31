using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Data.SqlClient;
using System.IO;
using System.Net.Mail;
using System.ServiceModel;
using System.Threading;

using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Logging;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Server
{
    /// <summary>
    /// Server boundary for the remote use cases.
    /// </summary>
    [ServiceBehavior(
        InstanceContextMode = InstanceContextMode.PerCall,
        ConcurrencyMode = ConcurrencyMode.Reentrant,
        IncludeExceptionDetailInFaults = false)]
    public partial class DominoService : ISessionService
    {
        private const string ServiceFailureReason = "The service could not complete the operation.";

        private readonly ILogger<DominoService> _logger;

        public DominoService()
            : this(LoggerFactoryProvider.CreateLogger<DominoService>())
        {
        }

        internal DominoService(ILogger<DominoService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Authenticates an account using its identifier and password.
        /// </summary>
        /// <param name = "credentials">
        /// Credentials supplied by the player.
        /// </param>
        /// <returns>The authenticated account.</returns>
        /// <exception cref = "FaultException{AccountIssue}">
        /// The account cannot sign in.
        /// </exception>
        /// <exception cref = "FaultException">
        /// Persistence failed.
        /// </exception>
        public PlayerAccount LoginWithAccount(Credentials credentials)
        {
            try
            {
                AuthenticationController controller = new AuthenticationController();
                return controller.LoginWithAccount(credentials);
            }
            catch (AccountRuleException ex)
            {
                _logger.LogDebug(ex, "Login rejected. Account issue: {AccountIssue}.", ex.Issue);
                throw new FaultException<AccountIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Account login could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (EntityException ex)
            {
                _logger.LogError(ex, "Account login could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Account login could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
        }

        /// <inheritdoc/>
        public GuestSession LoginAsGuest()
        {
            return SessionManager.CreateGuestSession();
        }

        /// <inheritdoc/>
        public void RenewSession(string sessionKey)
        {
            if (!SessionManager.RenewSession(sessionKey))
            {
                throw new FaultException<AccountIssue>(AccountIssue.InvalidSession);
            }
        }

        /// <inheritdoc/>
        public void Logout(string sessionKey)
        {
            if (string.IsNullOrWhiteSpace(sessionKey) || !SessionManager.RemoveSession(sessionKey))
            {
                throw new FaultException<AccountIssue>(AccountIssue.InvalidSession);
            }
        }
    }

    public partial class DominoService : IMatchHistoryService
    {
        /// <inheritdoc/>
        public MatchHistory GetMatchHistory(string sessionKey, int beforeMatchId)
        {
            int playerId = GetSessionPlayerId(sessionKey);
            try
            {
                return MatchHistoryController.GetHistory(playerId, beforeMatchId);
            }
            catch (SqlException ex)
            {
                throw CreateHistoryFault(ex);
            }
            catch (DataException ex)
            {
                throw CreateHistoryFault(ex);
            }
            catch (TimeoutException ex)
            {
                throw CreateHistoryFault(ex);
            }
            catch (InvalidOperationException ex)
            {
                throw CreateHistoryFault(ex);
            }
        }

        private FaultException CreateHistoryFault(Exception error)
        {
            _logger.LogError(error, "Match history could not be retrieved.");
            return new FaultException(ServiceFailureReason);
        }
    }

    public partial class DominoService : IRankingService
    {
        /// <summary>Gets the accounts with the most wins.</summary>
        /// <returns>The ranking entries.</returns>
        /// <exception cref = "FaultException">Persistence failed.</exception>
        public List<RankingEntry> GetTopWinsRanking()
        {
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                return new RankingController(storage).GetTopWinsRanking();
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Top wins ranking could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (EntityException ex)
            {
                _logger.LogError(ex, "Top wins ranking could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Top wins ranking could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
        }

        /// <summary>Gets the wins ranking position for a player.</summary>
        /// <param name = "playerId">The target player identifier.</param>
        /// <returns>The player ranking position.</returns>
        /// <exception cref = "FaultException">
        /// The request is invalid or persistence failed.
        /// </exception>
        public int GetWinsRankingPositionById(int playerId)
        {
            if (playerId <= 0)
            {
                FaultException fault = new FaultException("Invalid request.");
                _logger.LogWarning(fault, "Ranking rejected an invalid player identifier.");
                throw fault;
            }

            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                return new RankingController(storage).GetWinsRankingPositionById(playerId);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Wins ranking position could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (EntityException ex)
            {
                _logger.LogError(ex, "Wins ranking position could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Wins ranking position could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
        }
    }

    public partial class DominoService : IRegistrationService
    {
        /// <inheritdoc/>
        public int SendRegistrationCode(
            AccountRegistration registrationData, Guid verificationContext)
        {
            int SendCode()
            {
                return new RegistrationController().SendRegistrationCode(
                    registrationData, verificationContext);
            }

            return ExecuteRegistration(SendCode);
        }

        /// <inheritdoc/>
        public PlayerAccount Register(
            AccountRegistration registrationData, Guid verificationContext, string verificationCode)
        {
            PlayerAccount RegisterAccount()
            {
                return new RegistrationController()
                    .Register(registrationData, verificationContext, verificationCode);
            }

            return ExecuteRegistration(RegisterAccount);
        }

        private T ExecuteRegistration<T>(Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (RegistrationRuleException ex)
            {
                LogVerificationIssue("Registration", ex);
                throw new FaultException<RegistrationIssue>(ex.Issue);
            }
            catch (ArgumentNullException ex) when (ex.ParamName == "registrationData")
            {
                _logger.LogDebug(ex, "Registration rejected an incomplete request.");
                throw new FaultException<RegistrationIssue>(
                    RegistrationIssue.InvalidRegistrationData);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Registration could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (EntityException ex)
            {
                _logger.LogError(ex, "Registration could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Registration could not access persistence.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (DbEntityValidationException ex)
            {
                _logger.LogError(ex, "Registration failed persistence validation.");
                throw new FaultException(ServiceFailureReason);
            }
        }
    }

    public partial class DominoService : IAccountService
    {
        private const int MaxRecoveryWorkers = 8;

        private static readonly SemaphoreSlim recoveryWorkers = new SemaphoreSlim(
            MaxRecoveryWorkers);

        /// <inheritdoc/>
        public int RequestPasswordRecovery(string email, Guid verificationContext)
        {
            if (!recoveryWorkers.Wait(0))
            {
                _logger.LogWarning("Recovery email skipped: all recovery workers are busy.");
                throw new FaultException<RegistrationIssue>(
                    RegistrationIssue.VerificationUnavailable);
            }

            try
            {
                int SendRecoveryCode()
                {
                    return CreateAccountController().SendRecoveryCode(email, verificationContext);
                }

                return ExecuteAccountVerification(SendRecoveryCode);
            }
            finally
            {
                recoveryWorkers.Release();
            }
        }

        /// <inheritdoc/>
        public void VerifyRecoveryCode(string email, Guid verificationContext, string code)
        {
            bool ValidateCode()
            {
                CreateAccountController().VerifyRecoveryCode(email, verificationContext, code);
                return true;
            }

            ExecuteAccountVerification(ValidateCode);
        }

        /// <inheritdoc/>
        public void RecoverPassword(
            string email, Guid verificationContext, string code, string newPassword)
        {
            bool ResetPassword()
            {
                CreateAccountController().RecoverPassword(
                    email, verificationContext, code, newPassword);
                return true;
            }

            ExecuteAccountVerification(ResetPassword);
        }

        /// <inheritdoc/>
        public int SendEmailChangeCode(
            string sessionKey, string email, string password, Guid verificationContext)
        {
            ValidateSessionKey(sessionKey);

            int SendChangeCode()
            {
                return CreateAccountController().SendEmailChangeCode(
                    sessionKey, email, password, verificationContext);
            }

            return ExecuteAccountVerification(SendChangeCode);
        }

        /// <inheritdoc/>
        public void ChangeEmail(
            string sessionKey, string email, string password, Guid verificationContext, string code)
        {
            ValidateSessionKey(sessionKey);

            bool UpdateEmail()
            {
                CreateAccountController().ChangeEmail(
                    sessionKey, email, password, (verificationContext, code));
                return true;
            }

            ExecuteAccountVerification(UpdateEmail);
        }

        /// <inheritdoc/>
        public void ChangePreferredLanguage(string sessionKey, string preferredLanguageId)
        {
            const string PersistenceFailureMessage =
                "Preferred language change could not complete persistence.";
            int playerId = GetSessionPlayerId(sessionKey);
            try
            {
                AccountLanguageController controller = new AccountLanguageController(
                    LoggerFactoryProvider.CreateLogger<AccountLanguageController>());
                controller.ChangePreferredLanguage(playerId, preferredLanguageId);
            }
            catch (AccountRuleException ex)
            {
                _logger.LogDebug(
                    ex, "Preferred language change rejected. Account issue: {AccountIssue}.",
                    ex.Issue);
                throw new FaultException<AccountIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Preferred language change could not complete persistence.");
                throw new FaultException(ServiceFailureReason);
            }
        }

        /// <inheritdoc/>
        public void ChangePassword(string sessionKey, string currentPassword, string newPassword)
        {
            const string PersistenceFailureMessage =
                "Password change could not complete persistence.";
            ValidateSessionKey(sessionKey);
            try
            {
                AccountController controller = new AccountController(
                    LoggerFactoryProvider.CreateLogger<AccountController>());
                controller.ChangePassword(sessionKey, currentPassword, newPassword);
            }
            catch (AccountRuleException ex)
            {
                _logger.LogDebug(
                    ex, "Password change rejected. Account issue: {AccountIssue}.", ex.Issue);
                throw CreateAccountFault(ex.Issue);
            }
            catch (KeyNotFoundException)
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
        }

        /// <inheritdoc/>
        public void DeleteAccount(string sessionKey, string password)
        {
            const string PersistenceFailureMessage =
                "Account deletion could not complete persistence.";
            ValidateSessionKey(sessionKey);
            try
            {
                AccountController controller = new AccountController(
                    LoggerFactoryProvider.CreateLogger<AccountController>());
                int[] peers = controller.DeleteAccount(sessionKey, password);
                foreach (int peer in peers)
                {
                    SocialSubscriptions.Invalidate(peer);
                }
            }
            catch (AccountRuleException ex)
            {
                _logger.LogDebug(
                    ex, "Account deletion rejected. Account issue: {AccountIssue}.", ex.Issue);
                throw CreateAccountFault(ex.Issue);
            }
            catch (KeyNotFoundException)
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
        }

        private static AccountController CreateAccountController()
        {
            return new AccountController(LoggerFactoryProvider.CreateLogger<AccountController>());
        }

        private T ExecuteAccountVerification<T>(Func<T> operation,
            [System.Runtime.CompilerServices.CallerMemberName] string action = null)
        {
            try
            {
                return operation();
            }
            catch (AccountRuleException ex)
            {
                _logger.LogDebug("{Action} rejected. Account issue: {Issue}.", action, ex.Issue);
                throw CreateAccountFault(ex.Issue);
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning("{Action} requires an active session.", action);
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
            catch (RegistrationRuleException ex)
            {
                LogVerificationIssue(action, ex);
                throw new FaultException<RegistrationIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                throw AccountPersistenceFault(ex, action);
            }
            catch (EntityException ex)
            {
                throw AccountPersistenceFault(ex, action);
            }
            catch (DbUpdateException ex)
            {
                throw AccountPersistenceFault(ex, action);
            }
            catch (DbEntityValidationException ex)
            {
                throw AccountPersistenceFault(ex, action);
            }
        }

        private void LogVerificationIssue(string action, RegistrationRuleException error)
        {
            if (error.Issue == RegistrationIssue.VerificationMailRejected ||
                error.Issue == RegistrationIssue.VerificationMailUncertain ||
                error.Issue == RegistrationIssue.VerificationUnavailable)
            {
                _logger.LogWarning(error,
                    "{Action} failed. Issue: {Issue}. SMTP: {SmtpStatus}.",
                    action, error.Issue, error.Data["SmtpStatus"]);
                return;
            }

            _logger.LogDebug("{Action} rejected. Verification issue: {Issue}.",
                action, error.Issue);
        }

        private FaultException AccountPersistenceFault(Exception error, string action)
        {
            // Provider messages can include personal data or values from unique indexes.
            Exception cause = error.GetBaseException();
            _logger.LogError(error,
                "{Action} persistence failure. Type: {Type}. Cause: {Cause}. SQL: {Number}. " +
                "Line: {Line}.",
                action, error.GetType().Name, cause.GetType().Name, (cause as SqlException)?.Number,
                (cause as SqlException)?.LineNumber);
            return new FaultException(ServiceFailureReason);
        }
    }

    public partial class DominoService : IProfileService
    {
        /// <inheritdoc/>
        public PlayerProfile GetMyProfile(string sessionKey)
        {
            return GetPlayerProfile(GetSessionPlayerId(sessionKey), publicView: false);
        }

        /// <inheritdoc/>
        public void UpdateProfileName(string sessionKey, string username)
        {
            const string PersistenceFailureMessage = "Profile update could not access persistence.";
            int playerId = GetSessionPlayerId(sessionKey);
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                ProfileController controller = new ProfileController(storage);
                controller.UpdateProfileName(playerId, username);
            }
            catch (ProfileRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Profile update rejected. Profile issue: {ProfileIssue}.",
                    ex.Issue);
                throw new FaultException<ProfileIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(ex, "Profile update failed persistence validation.");
            }
        }

        /// <inheritdoc/>
        public void UpdateProfileWithPicture(
            string sessionKey,
            string username,
            ProfilePicture picture)
        {
            const string PersistenceFailureMessage =
                "Profile and picture update could not access persistence.";
            int playerId = GetSessionPlayerId(sessionKey);
            if (picture == null)
            {
                _logger.LogDebug("Profile and picture update rejected an incomplete request.");
                throw new FaultException<ProfileIssue>(ProfileIssue.InvalidProfilePicture);
            }

            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                ProfileController controller = new ProfileController(storage);
                controller.UpdateProfileWithPicture(playerId, username, picture);
            }
            catch (ProfileRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Profile and picture update rejected. Profile issue: {ProfileIssue}.",
                    ex.Issue);
                throw new FaultException<ProfileIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(
                    ex,
                    "Profile and picture update failed persistence validation.");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Profile update could not write picture storage.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "Profile update could not write picture storage.");
                throw new FaultException(ServiceFailureReason);
            }
        }

        /// <inheritdoc/>
        public void SetProfilePicture(string sessionKey, ProfilePicture picture)
        {
            const string PersistenceFailureMessage =
                "Picture replacement could not access persistence.";
            int playerId = GetSessionPlayerId(sessionKey);
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                ProfilePictureController controller = new ProfilePictureController(storage);
                controller.SetProfilePicture(playerId, picture);
            }
            catch (ProfileRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Picture replacement rejected. Profile issue: {ProfileIssue}.",
                    ex.Issue);
                throw new FaultException<ProfileIssue>(ex.Issue);
            }
            catch (ArgumentNullException ex) when (ex.ParamName == nameof(picture))
            {
                _logger.LogDebug(ex, "Picture replacement rejected an incomplete request.");
                throw new FaultException<ProfileIssue>(
                    ProfileIssue.InvalidProfilePicture);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(
                    ex,
                    "Picture replacement failed persistence validation.");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Picture replacement could not write picture storage.");
                throw new FaultException(ServiceFailureReason);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "Picture replacement could not write picture storage.");
                throw new FaultException(ServiceFailureReason);
            }
        }

        /// <inheritdoc/>
        public void RemoveProfilePicture(string sessionKey)
        {
            const string PersistenceFailureMessage =
                "Picture removal could not access persistence.";
            int playerId = GetSessionPlayerId(sessionKey);
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                ProfilePictureController controller = new ProfilePictureController(storage);
                controller.RemoveProfilePicture(playerId);
            }
            catch (ProfileRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Picture removal rejected. Profile issue: {ProfileIssue}.",
                    ex.Issue);
                throw new FaultException<ProfileIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreatePersistenceFault(ex, "Picture removal failed persistence validation.");
            }
        }

        private static FaultException CreateAccountFault(AccountIssue issue)
        {
            if (issue == AccountIssue.GuestNotAllowed)
            {
                return new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired);
            }

            return new FaultException<AccountIssue>(issue);
        }

        private PlayerProfile GetPlayerProfile(int playerId, bool publicView)
        {
            const string PersistenceFailureMessage =
                "Profile retrieval could not access persistence.";
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                ProfileController controller = new ProfileController(storage);
                return publicView
                    ? controller.GetPublicProfile(playerId)
                    : controller.GetProfile(playerId);
            }
            catch (ProfileRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Profile retrieval rejected. Profile issue: {ProfileIssue}.",
                    ex.Issue);
                throw new FaultException<ProfileIssue>(ex.Issue);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (DbUpdateException ex)
            {
                throw CreatePersistenceFault(ex, PersistenceFailureMessage);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Profile retrieval could not reconstruct the stored profile.");
                throw new FaultException(ServiceFailureReason);
            }
        }

        private FaultException CreatePersistenceFault(Exception ex, string message)
        {
            _logger.LogError(ex, message);
            return new FaultException(ServiceFailureReason);
        }

        private int GetSessionPlayerId(string sessionKey)
        {
            ValidateSessionKey(sessionKey);

            try
            {
                return SessionManager.GetPlayerId(sessionKey);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogDebug(ex, "Authenticated operation rejected an unavailable session.");
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
            catch (AccountRuleException ex) when (ex.Issue == AccountIssue.GuestNotAllowed)
            {
                throw new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired);
            }
        }

        private void ValidateSessionKey(string sessionKey)
        {
            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                _logger.LogDebug("Authenticated operation rejected a missing session.");
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
        }
    }

    public partial class DominoService : IInvitationService
    {
        /// <inheritdoc/>
        public List<InvitableFriend> GetInvitableFriends(string sessionKey)
        {
            int hostPlayerId = GetAvailableRegisteredPlayerId(sessionKey);
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                InvitationController controller = new InvitationController(
                    LobbyManager.Instance,
                    LobbyInvitationManager.Instance,
                    storage);
                return controller.GetInvitableFriends(hostPlayerId);
            }
            catch (LobbyRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Invitable friends rejected. Lobby issue: {LobbyIssue}.",
                    ex.Issue);
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogDebug(ex, "Invitable friends denied for non-host player.");
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, "Invitable friends could not access persistence.");
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, "Invitable friends could not access persistence.");
            }
        }

        /// <inheritdoc/>
        public bool SendLobbyInvitation(string sessionKey, int targetPlayerId)
        {
            int hostPlayerId = GetAvailableRegisteredPlayerId(sessionKey);
            try
            {
                ProfilePictureStorage storage = new ProfilePictureStorage(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
                InvitationController controller = new InvitationController(
                    LobbyManager.Instance,
                    LobbyInvitationManager.Instance,
                    storage);
                return controller.SendInvitation(hostPlayerId, targetPlayerId);
            }
            catch (LobbyRuleException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Lobby invitation rejected. Lobby issue: {LobbyIssue}.",
                    ex.Issue);
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogDebug(ex, "Lobby invitation denied for non-host player.");
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }
            catch (SmtpException ex)
            {
                _logger.LogWarning(
                    "Gmail rejected a lobby invitation. SMTP status: {Status}.",
                    ex.StatusCode);
                throw new FaultException("The invitation email could not be sent.");
            }
            catch (FormatException)
            {
                _logger.LogWarning("The invitation email address is invalid.");
                throw new FaultException("The invitation email could not be sent.");
            }
            catch (InvalidOperationException)
            {
                _logger.LogWarning(
                    "The Gmail sender could not be configured for lobby invitations.");
                throw new FaultException("The invitation email could not be sent.");
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, "Lobby invitation could not access persistence.");
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, "Lobby invitation could not access persistence.");
            }
        }

        /// <inheritdoc/>
        public List<LobbyInvitation> GetPendingLobbyInvitations(string sessionKey)
        {
            int playerId = GetAvailableRegisteredPlayerId(sessionKey);
            return LobbyInvitationManager.Instance.GetForReceiver(playerId);
        }

        private int GetAvailableRegisteredPlayerId(string sessionKey)
        {
            int playerId = GetSessionPlayerId(sessionKey);
            try
            {
                if (!SocialController.IsAvailable(playerId))
                {
                    SessionManager.RemoveSession(sessionKey);
                    throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
                }

                return playerId;
            }
            catch (SqlException ex)
            {
                throw CreatePersistenceFault(ex, "Invitation session validation failed.");
            }
            catch (EntityException ex)
            {
                throw CreatePersistenceFault(ex, "Invitation session validation failed.");
            }
        }
    }
}
