using System.ServiceModel;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>
    /// Binds a duplex channel to a participant for waiting room operations.
    /// </summary>
    [ServiceContract(
        Namespace = "urn:domino-all-fives:services",
        CallbackContract = typeof(ILobbyCallback),
        SessionMode = SessionMode.Required)]
    public interface ILobbyService
    {
        /// <summary>
        /// Associates the duplex connection and callback with an authenticated player.
        /// </summary>
        /// <param name = "sessionKey">The authentication token for the player session.</param>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException">
        /// The server cannot resolve the player session because persistence failed.
        /// </exception>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        void OpenLobbySession(string sessionKey);

        /// <summary>
        /// Creates a lobby owned by the authenticated player.
        /// </summary>
        /// <param name = "settings">The requested lobby configuration.</param>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException{LobbyIssue}">
        /// The requested operation violates a lobby rule or the lobby is unavailable.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        void CreateLobby(LobbySettings settings);

        /// <summary>
        /// Adds the authenticated player to an existing lobby.
        /// </summary>
        /// <param name = "lobbyCode">The code identifying the target lobby.</param>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException{LobbyIssue}">
        /// The requested operation violates a lobby rule or the lobby is unavailable.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        void JoinLobby(string lobbyCode);

        /// <summary>Sends the current host's lobby code to the specified email address.</summary>
        [OperationContract(IsInitiating = false)]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(LobbyIssue))]
        void SendLobbyInvitation(string recipientEmail);

        /// <summary>
        /// Removes the authenticated player from the current lobby.
        /// </summary>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException{LobbyIssue}">
        /// The requested operation violates a lobby rule or the lobby is unavailable.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        void LeaveLobby();

        /// <summary>Expels a participant from the host's waiting lobby.</summary>
        [OperationContract(IsInitiating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        void KickPlayer(int lobbyId, int targetPlayerId);

        /// <summary>
        /// Retrieves a lobby snapshot for an authenticated connection.
        /// </summary>
        /// <param name = "lobbyCode">The code identifying the requested lobby.</param>
        /// <returns>The current lobby snapshot.</returns>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException{LobbyIssue}">
        /// The requested operation violates a lobby rule or the lobby is unavailable.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        Lobby GetLobby(string lobbyCode);

        /// <summary>Renews a waiting seat for the authenticated channel.</summary>
        [OperationContract]
        [FaultContract(typeof(AccessIssue))]
        bool RenewLobby(int lobbyId);

        /// <summary>
        /// Starts a match for the current lobby and notifies its participants.
        /// </summary>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException{LobbyIssue}">
        /// The requested operation violates a lobby rule or the lobby is unavailable.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        void StartMatch();

        /// <summary>
        /// Closes the current lobby when the authenticated player is its owner.
        /// </summary>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException{LobbyIssue}">
        /// The requested operation violates a lobby rule or the lobby is unavailable.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(LobbyIssue))]
        [FaultContract(typeof(AccessIssue))]
        void CloseLobby();
    }
}
