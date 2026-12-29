using System.ServiceModel;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>
    /// Exposes account authentication and session creation over WCF.
    /// </summary>
    [ServiceContract(Name = "ISessionAccount", Namespace = "urn:domino-all-fives:services")]
    public interface ISessionService
    {
        /// <summary>
        /// Authenticates credentials and returns the account with its server session.
        /// </summary>
        /// <param name = "credentials">The account identifier and password to validate.</param>
        /// <returns>The authenticated account and its session token.</returns>
        /// <exception cref="FaultException{AccountIssue}">
        /// The credentials are invalid or the account is banned.
        /// </exception>
        /// <exception cref="FaultException">
        /// The server cannot authenticate the account because persistence failed.
        /// </exception>
        [OperationContract]
        [FaultContract(typeof(AccountIssue))]
        PlayerAccount LoginWithAccount(Credentials credentials);

        /// <summary>Creates a temporary guest identity and its session.</summary>
        [OperationContract]
        [FaultContract(typeof(AccountIssue))]
        GuestSession LoginAsGuest();

        /// <summary>Extends the lease for a currently active session.</summary>
        [OperationContract]
        [FaultContract(typeof(AccountIssue))]
        void RenewSession(string sessionKey);

        /// <summary>Ends the session identified by the supplied key.</summary>
        [OperationContract]
        [FaultContract(typeof(AccountIssue))]
        void Logout(string sessionKey);
    }
}
