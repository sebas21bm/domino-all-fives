using System.Collections.Generic;

using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Interfaces
{
    /// <summary>
    /// Defines client operations for loading invitable friends and managing lobby invitations.
    /// </summary>
    public interface IInvitationClient
    {
        /// <summary>
        /// Retrieves eligible friends with their current presence and invitation status.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the host session.</param>
        /// <returns>The list of friends eligible to be invited.</returns>
        List<InvitableFriend> GetInvitableFriends(string sessionKey);

        /// <summary>
        /// Sends a lobby invitation in-game when online, or by email when offline.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the host session.</param>
        /// <param name="targetPlayerId">The identifier of the invited friend.</param>
        /// <returns><c>true</c> if a new invitation was sent; <c>false</c> if already invited.</returns>
        bool SendLobbyInvitation(string sessionKey, int targetPlayerId);

        /// <summary>
        /// Retrieves active pending lobby invitations for the authenticated player.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the player session.</param>
        /// <returns>The list of active pending invitations.</returns>
        List<LobbyInvitation> GetPendingLobbyInvitations(string sessionKey);
    }
}