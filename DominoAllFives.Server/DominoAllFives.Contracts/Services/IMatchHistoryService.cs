using System.ServiceModel;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>Provides read-only access to the authenticated player's completed matches.</summary>
    [ServiceContract(Namespace = "urn:domino-all-fives:services")]
    public interface IMatchHistoryService
    {
        /// <summary>Gets the caller's completed matches, newest first.</summary>
        /// <param name="sessionKey">The active account session.</param>
        /// <returns>The history with an empty collection if there are no matches.</returns>
        /// <exception cref="FaultException{AccessIssue}">An account session is required.</exception>
        /// <exception cref="FaultException">The history could not be retrieved.</exception>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        MatchHistory GetMatchHistory(string sessionKey, int beforeMatchId);
    }
}
