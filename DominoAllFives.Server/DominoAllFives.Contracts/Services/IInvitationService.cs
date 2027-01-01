using System.Collections.Generic;
using System.ServiceModel;

using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>
    /// Provides authenticated request-response operations for lobby invitations.
    /// </summary>
    [ServiceContract(Namespace = "urn:domino-all-fives:services")]
    public interface IInvitationService
    {
        /// <summary>
        /// Retrieves eligible friends, presence and invitation status for the lobby.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the host session.</param>
        /// <returns>The list of friends eligible to be invited.</returns>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(LobbyIssue))]
        List<InvitableFriend> GetInvitableFriends(string sessionKey);

        /// <summary>
        /// Sends a lobby invitation in-game when the friend is online, or by email when offline.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the host session.</param>
        /// <param name="targetPlayerId">The identifier of the invited friend.</param>
        /// <returns>True for a new invitation, false for a duplicate.</returns>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(LobbyIssue))]
        bool SendLobbyInvitation(string sessionKey, int targetPlayerId);

        /// <summary>
        /// Retrieves active pending lobby invitations for the authenticated player.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the player session.</param>
        /// <returns>The list of active pending invitations.</returns>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        List<LobbyInvitation> GetPendingLobbyInvitations(string sessionKey);
    }
}