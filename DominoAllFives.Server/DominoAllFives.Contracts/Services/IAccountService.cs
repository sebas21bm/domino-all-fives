using System;
using System.ServiceModel;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>Manages settings and deletion for the account identified by a session.</summary>
    [ServiceContract(Namespace = "urn:domino-all-fives:services")]
    public interface IAccountService
    {
        /// <summary>Returns the resend delay after activating a recovery code.</summary>
        [OperationContract]
        [FaultContract(typeof(RegistrationIssue))]
        [FaultContract(typeof(AccountIssue))]
        int RequestPasswordRecovery(string email, Guid verificationContext);

        /// <summary>Checks a recovery code without consuming it.</summary>
        [OperationContract]
        [FaultContract(typeof(RegistrationIssue))]
        [FaultContract(typeof(AccountIssue))]
        void VerifyRecoveryCode(string email, Guid verificationContext, string code);

        /// <summary>Verifies the code and replaces the password for the eligible account.</summary>
        [OperationContract]
        [FaultContract(typeof(RegistrationIssue))]
        [FaultContract(typeof(AccountIssue))]
        void RecoverPassword(string email,
            Guid verificationContext, string code, string newPassword);

        /// <summary>
        /// Requests a code for a new address after checking the current password.
        /// </summary>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(RegistrationIssue))]
        [FaultContract(typeof(AccountIssue))]
        int SendEmailChangeCode(
            string sessionKey, string email, string password, Guid verificationContext);

        /// <summary>
        /// Verifies ownership of the new address and changes the session account email.
        /// </summary>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(RegistrationIssue))]
        [FaultContract(typeof(AccountIssue))]
        void ChangeEmail(string sessionKey,
            string email, string password, Guid verificationContext, string code);

        /// <summary>Changes the password of the account identified by the session.</summary>
        /// <param name = "sessionKey">The server-issued account session.</param>
        /// <param name = "currentPassword">The password to verify.</param>
        /// <param name = "newPassword">The requested replacement password.</param>
        /// <exception cref = "FaultException{AccessIssue}">The session is unavailable.</exception>
        /// <exception cref = "FaultException{AccountIssue}">
        /// The account or password was rejected.
        /// </exception>
        /// <exception cref = "FaultException">Persistence failed.</exception>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(AccountIssue))]
        void ChangePassword(string sessionKey, string currentPassword, string newPassword);

        /// <summary>Logically deletes the account and revokes its session after saving.</summary>
        /// <param name = "sessionKey">The server-issued account session.</param>
        /// <param name = "password">The current password to verify.</param>
        /// <exception cref = "FaultException{AccessIssue}">The session is unavailable.</exception>
        /// <exception cref = "FaultException{AccountIssue}">
        /// The account or password was rejected.
        /// </exception>
        /// <exception cref = "FaultException">Persistence failed.</exception>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(AccountIssue))]
        void DeleteAccount(string sessionKey, string password);

        /// <summary>Stores the preferred language for the session's account.</summary>
        /// <param name = "sessionKey">The server-issued account session.</param>
        /// <param name = "preferredLanguageId">The requested language identifier.</param>
        /// <exception cref = "FaultException{AccessIssue}">The session is unavailable.</exception>
        /// <exception cref = "FaultException{AccountIssue}">
        /// The account is unavailable or the language is unsupported.
        /// </exception>
        /// <exception cref = "FaultException">Persistence failed.</exception>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(AccountIssue))]
        void ChangePreferredLanguage(string sessionKey, string preferredLanguageId);
    }
}
