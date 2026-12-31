using System;
using System.Collections.Generic;

using DominoAllFives.Contracts.Domain;

namespace DominoAllFives.BusinessLogic.Managers
{
    /// <summary>
    /// Manages active lobby invitations in memory for waiting lobbies.
    /// </summary>
    public sealed class LobbyInvitationManager
    {
        private static readonly LobbyInvitationManager instance = new LobbyInvitationManager();

        private readonly object _syncRoot = new object();
        private readonly Dictionary<int, Dictionary<int, LobbyInvitation>> _invitationsByReceiver =
            new Dictionary<int, Dictionary<int, LobbyInvitation>>();
        private readonly Dictionary<int, HashSet<int>> _invitedPlayersByLobby =
            new Dictionary<int, HashSet<int>>();

        public static LobbyInvitationManager Instance
        {
            get
            {
                return instance;
            }
        }

        public bool TryAddInGameInvitation(
            int lobbyId,
            string lobbyCode,
            string senderUsername,
            byte[] senderPicture,
            int receiverPlayerId)
        {
            if (lobbyId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lobbyId));
            }

            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                throw new ArgumentException("Lobby code is required.", nameof(lobbyCode));
            }

            if (string.IsNullOrWhiteSpace(senderUsername))
            {
                throw new ArgumentException("Sender username is required.", nameof(senderUsername));
            }

            if (receiverPlayerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(receiverPlayerId));
            }

            lock (_syncRoot)
            {
                HashSet<int> invitedPlayers = GetOrCreateInvitedSet(lobbyId);
                if (!invitedPlayers.Add(receiverPlayerId))
                {
                    return false;
                }

                Dictionary<int, LobbyInvitation> receiverInvitations;
                if (!_invitationsByReceiver.TryGetValue(receiverPlayerId, out receiverInvitations))
                {
                    receiverInvitations = new Dictionary<int, LobbyInvitation>();
                    _invitationsByReceiver.Add(receiverPlayerId, receiverInvitations);
                }

                receiverInvitations[lobbyId] = new LobbyInvitation
                {
                    LobbyCode = lobbyCode,
                    SenderUsername = senderUsername,
                    SenderPicture = senderPicture
                };
                return true;
            }
        }

        public bool TryMarkOfflineInvited(int lobbyId, int receiverPlayerId)
        {
            if (lobbyId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lobbyId));
            }

            if (receiverPlayerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(receiverPlayerId));
            }

            lock (_syncRoot)
            {
                HashSet<int> invitedPlayers = GetOrCreateInvitedSet(lobbyId);
                return invitedPlayers.Add(receiverPlayerId);
            }
        }

        public void UnmarkOfflineInvited(int lobbyId, int receiverPlayerId)
        {
            lock (_syncRoot)
            {
                HashSet<int> invitedPlayers;
                if (!_invitedPlayersByLobby.TryGetValue(lobbyId, out invitedPlayers))
                {
                    return;
                }

                invitedPlayers.Remove(receiverPlayerId);
                if (invitedPlayers.Count == 0)
                {
                    _invitedPlayersByLobby.Remove(lobbyId);
                }
            }
        }

        public HashSet<int> GetInvitedPlayerIds(int lobbyId)
        {
            lock (_syncRoot)
            {
                HashSet<int> invitedPlayers;
                if (!_invitedPlayersByLobby.TryGetValue(lobbyId, out invitedPlayers))
                {
                    return new HashSet<int>();
                }

                return new HashSet<int>(invitedPlayers);
            }
        }

        public List<LobbyInvitation> GetForReceiver(int receiverPlayerId)
        {
            lock (_syncRoot)
            {
                List<LobbyInvitation> result = new List<LobbyInvitation>();
                Dictionary<int, LobbyInvitation> receiverInvitations;
                if (!_invitationsByReceiver.TryGetValue(receiverPlayerId, out receiverInvitations))
                {
                    return result;
                }

                foreach (LobbyInvitation invitation in receiverInvitations.Values)
                {
                    result.Add(CopyInvitation(invitation));
                }

                return result;
            }
        }

        public void RemoveForReceiverAndLobby(int receiverPlayerId, int lobbyId)
        {
            lock (_syncRoot)
            {
                Dictionary<int, LobbyInvitation> receiverInvitations;
                if (_invitationsByReceiver.TryGetValue(receiverPlayerId, out receiverInvitations))
                {
                    receiverInvitations.Remove(lobbyId);
                    if (receiverInvitations.Count == 0)
                    {
                        _invitationsByReceiver.Remove(receiverPlayerId);
                    }
                }

                HashSet<int> invitedPlayers;
                if (_invitedPlayersByLobby.TryGetValue(lobbyId, out invitedPlayers))
                {
                    invitedPlayers.Remove(receiverPlayerId);
                    if (invitedPlayers.Count == 0)
                    {
                        _invitedPlayersByLobby.Remove(lobbyId);
                    }
                }
            }
        }

        public void RemoveForLobby(int lobbyId)
        {
            lock (_syncRoot)
            {
                _invitedPlayersByLobby.Remove(lobbyId);

                List<int> emptyReceivers = new List<int>();
                foreach (KeyValuePair<int, Dictionary<int, LobbyInvitation>> entry in _invitationsByReceiver)
                {
                    entry.Value.Remove(lobbyId);
                    if (entry.Value.Count == 0)
                    {
                        emptyReceivers.Add(entry.Key);
                    }
                }

                foreach (int receiverId in emptyReceivers)
                {
                    _invitationsByReceiver.Remove(receiverId);
                }
            }
        }

        private HashSet<int> GetOrCreateInvitedSet(int lobbyId)
        {
            HashSet<int> invitedPlayers;
            if (!_invitedPlayersByLobby.TryGetValue(lobbyId, out invitedPlayers))
            {
                invitedPlayers = new HashSet<int>();
                _invitedPlayersByLobby.Add(lobbyId, invitedPlayers);
            }

            return invitedPlayers;
        }

        private static LobbyInvitation CopyInvitation(LobbyInvitation source)
        {
            byte[] pictureCopy = null;
            if (source.SenderPicture != null)
            {
                pictureCopy = (byte[])source.SenderPicture.Clone();
            }

            return new LobbyInvitation
            {
                LobbyCode = source.LobbyCode,
                SenderUsername = source.SenderUsername,
                SenderPicture = pictureCopy
            };
        }
    }
}