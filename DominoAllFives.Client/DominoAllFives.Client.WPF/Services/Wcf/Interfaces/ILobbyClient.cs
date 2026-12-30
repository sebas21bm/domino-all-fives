using System;
using System.ServiceModel;
using LobbyService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Interfaces
{
    public interface ILobbyClient : IDisposable
    {
        event Action<Lobby> LobbyChanged;
        event Action LobbyClosed;
        event Action<bool> PlayerExpelled;
        event Action<int> MatchStarted;
        CommunicationState State { get; }

        Lobby CurrentLobby { get; }

        bool IsActive { get; }

        bool WasCreatedByThisClient { get; }

        bool WasClosed { get; }

        bool? ExpulsionBan { get; }

        int ProvisionalMatchId { get; }

        void CreateLobby(LobbySettings settings);
        void JoinLobby(string lobbyCode);
        void SendLobbyInvitation(string recipientEmail);
        Lobby GetLobby(string lobbyCode);
        bool RenewLobby(Lobby lobby, bool reconnect);
        void LeaveLobby();
        void KickPlayer(int lobbyId, int targetPlayerId);
        void StartMatch();
        void CloseLobby();
        void Reset();
    }
}
