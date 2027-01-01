using System;
using System.Collections.Generic;

using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Rules;

namespace DominoAllFives.BusinessLogic.Managers
{
    public sealed class LobbyManager
    {
        private const int LobbyCodeLength = 6;

        private static readonly LobbyManager instance = new LobbyManager();
        private static readonly TimeSpan silence = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan grace = TimeSpan.FromSeconds(45);

        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, Lobby> _lobbies =
            new Dictionary<string, Lobby>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, string> _playerLobbyCodes = new Dictionary<int, string>();
        private readonly HashSet<int> _pendingExpulsions = new HashSet<int>();
        private readonly Dictionary<int, LobbyConnection> _connections =
            new Dictionary<int, LobbyConnection>();
        private int _nextLobbyId = 1;

        public static LobbyManager Instance
        {
            get
            {
                return instance;
            }
        }

        public Lobby CreateLobby(Player host, LobbySettings settings)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            if (host.IsGuest || host.PlayerId <= 0)
            {
                throw new UnauthorizedAccessException();
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            lock (_syncRoot)
            {
                ValidatePlayerCanEnterLobby(host.PlayerId);
                string code = GenerateLobbyCode();
                Lobby lobby = new Lobby
                {
                    LobbyId = _nextLobbyId++,
                    LobbyCode = code,
                    Host = CopyPlayer(host),
                    Participants = new List<Player> { CopyPlayer(host) },
                    KickedPlayers = new List<Player>(),
                    Settings = CopySettings(settings),
                    State = LobbyState.Waiting
                };
                _lobbies.Add(code, lobby);
                _playerLobbyCodes.Add(host.PlayerId, code);
                return CreateSnapshot(lobby);
            }
        }

        public Lobby JoinPlayer(Player player, string lobbyCode)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (lobbyCode == null)
            {
                throw new ArgumentNullException(nameof(lobbyCode));
            }

            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                throw new ArgumentException(
                    "The lobby code cannot be empty.",
                    nameof(lobbyCode));
            }

            lock (_syncRoot)
            {
                ValidatePlayerCanEnterLobby(player.PlayerId);
                Lobby lobby = GetRegisteredLobby(lobbyCode);
                if (lobby.State == LobbyState.InProgress)
                {
                    throw new LobbyRuleException(LobbyIssue.AlreadyStarted);
                }

                ValidateLobbyIsWaiting(lobby);
                foreach (Player kickedPlayer in lobby.KickedPlayers)
                {
                    if (kickedPlayer.PlayerId == player.PlayerId)
                    {
                        throw new LobbyRuleException(LobbyIssue.PlayerExpelled);
                    }
                }

                if (lobby.Participants.Count >= lobby.Settings.MaxPlayers)
                {
                    throw new LobbyRuleException(LobbyIssue.Full);
                }

                lobby.Participants.Add(CopyPlayer(player));
                _playerLobbyCodes.Add(player.PlayerId, lobby.LobbyCode);
                return CreateSnapshot(lobby);
            }
        }

        public Player BeginExpulsion(int hostId, int lobbyId, int expelledPlayerId)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(hostId);
                ValidatePlayerIsHost(lobby, hostId);
                ValidateLobbyIsWaiting(lobby);
                if (lobby.LobbyId != lobbyId)
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                if (hostId == expelledPlayerId)
                {
                    throw new LobbyRuleException(LobbyIssue.SelfExpulsionNotAllowed);
                }

                Player expelledPlayer = FindPlayer(lobby.Participants, expelledPlayerId);
                _pendingExpulsions.Add(lobbyId);
                return CopyPlayer(expelledPlayer);
            }
        }

        public Lobby CompleteExpulsion(int hostId, int lobbyId, int expelledPlayerId)
        {
            lock (_syncRoot)
            {
                if (!_pendingExpulsions.Contains(lobbyId))
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                Lobby lobby = GetPlayerLobby(hostId);
                ValidatePlayerIsHost(lobby, hostId);
                if (lobby.LobbyId != lobbyId || lobby.State != LobbyState.Waiting)
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                Player expelledPlayer = FindPlayer(lobby.Participants, expelledPlayerId);
                lobby.Participants.Remove(expelledPlayer);
                lobby.KickedPlayers.Add(expelledPlayer);
                _connections.Remove(expelledPlayerId);
                _playerLobbyCodes.Remove(expelledPlayerId);
                _pendingExpulsions.Remove(lobbyId);
                return CreateSnapshot(lobby);
            }
        }

        public void CancelExpulsion(int lobbyId)
        {
            lock (_syncRoot)
            {
                _pendingExpulsions.Remove(lobbyId);
            }
        }

        public Lobby LeavePlayer(int playerId)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(playerId);
                ValidateLobbyIsWaiting(lobby);
                if (lobby.Host.PlayerId == playerId)
                {
                    RemoveLobby(lobby);
                    return CreateSnapshot(lobby);
                }

                lobby.Participants.Remove(FindPlayer(lobby.Participants, playerId));
                _connections.Remove(playerId);
                _playerLobbyCodes.Remove(playerId);
                return CreateSnapshot(lobby);
            }
        }

        /// <summary>Releases an expired guest in a waiting lobby.</summary>
        public bool TryReleaseWaitingGuest(int participationId, out Lobby snapshot)
        {
            lock (_syncRoot)
            {
                snapshot = null;
                if (participationId >= 0
                    || !_playerLobbyCodes.TryGetValue(participationId, out string code)
                    || !_lobbies.TryGetValue(code, out Lobby lobby)
                    || lobby.State != LobbyState.Waiting)
                {
                    return false;
                }

                lobby.Participants.Remove(FindPlayer(lobby.Participants, participationId));
                _connections.Remove(participationId);
                _playerLobbyCodes.Remove(participationId);
                snapshot = CreateSnapshot(lobby);
                return true;
            }
        }

        public Lobby GetLobby(string lobbyCode)
        {
            lock (_syncRoot)
            {
                return CreateSnapshot(GetRegisteredLobby(lobbyCode));
            }
        }

        public Lobby GetLobbyForInvitation(int playerId)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(playerId);
                ValidatePlayerIsHost(lobby, playerId);
                ValidateLobbyIsWaiting(lobby);
                return CreateSnapshot(lobby);
            }
        }

        internal bool ReserveInvitation(
            int hostId, InvitationReservation reservation, LobbyInvitationManager invitations)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(hostId);
                if (lobby.LobbyId != reservation.LobbyId)
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                ValidatePlayerIsHost(lobby, hostId);
                ValidateLobbyIsWaiting(lobby);
                ValidateTargetInLobby(lobby, reservation.ReceiverId);
                LobbyInvitation invitation = new LobbyInvitation
                {
                    LobbyCode = lobby.LobbyCode,
                    SenderUsername = lobby.Host.Username,
                    SenderPicture = lobby.Host.Picture?.ImageData
                };
                return invitations.Register(reservation, invitation);
            }
        }

        internal static void ValidateTargetInLobby(Lobby lobby, int targetPlayerId)
        {
            if (lobby.Participants.Count >= lobby.Settings.MaxPlayers)
            {
                throw new LobbyRuleException(LobbyIssue.Full);
            }

            foreach (Player participant in lobby.Participants)
            {
                if (participant.PlayerId == targetPlayerId)
                {
                    throw new LobbyRuleException(LobbyIssue.PlayerAlreadyInLobby);
                }
            }

            foreach (Player kicked in lobby.KickedPlayers)
            {
                if (kicked.PlayerId == targetPlayerId)
                {
                    throw new LobbyRuleException(LobbyIssue.PlayerExpelled);
                }
            }
        }

        /// <summary>Tracks membership separately from the lifetime of the WCF channel.</summary>
        public void TrackConnection(int playerId, int lobbyId, string sessionKey, DateTime now)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(playerId);
                if (lobby.LobbyId != lobbyId)
                {
                    throw new LobbyRuleException(LobbyIssue.PlayerNotInLobby);
                }

                _connections[playerId] = new LobbyConnection
                {
                    SessionKey = sessionKey,
                    LastSeen = now
                };
            }
        }

        public (bool Retained, Lobby Restored) RenewConnection(
            int playerId,
            int lobbyId,
            string sessionKey,
            DateTime now)
        {
            lock (_syncRoot)
            {
                Lobby restored = null;
                if (!_connections.TryGetValue(playerId, out LobbyConnection connection)
                    || connection.SessionKey != sessionKey
                    || now >= connection.Deadline)
                {
                    return (false, null);
                }

                Lobby lobby = GetPlayerLobby(playerId);
                if (lobby.LobbyId != lobbyId)
                {
                    return (false, null);
                }

                connection.LastSeen = now;
                if (connection.Deadline.HasValue)
                {
                    connection.Deadline = null;
                    FindPlayer(lobby.Participants, playerId).Presence = PlayerPresence.Online;
                    restored = CreateSnapshot(lobby);
                }

                return (true, restored);
            }
        }

        public void MarkDisconnected(int playerId, string sessionKey, DateTime now)
        {
            lock (_syncRoot)
            {
                if (_connections.TryGetValue(playerId, out LobbyConnection connection)
                    && connection.SessionKey == sessionKey
                    && !connection.Deadline.HasValue)
                {
                    connection.Deadline = now + grace;
                }
            }
        }

        /// <summary>Expires only waiting seats. Active games manage their own recovery.</summary>
        public List<Lobby> CheckConnections(DateTime now, string endedSession = null)
        {
            List<Lobby> changes = new List<Lobby>();
            lock (_syncRoot)
            {
                foreach (int id in new List<int>(_connections.Keys))
                {
                    if (!_connections.TryGetValue(id, out LobbyConnection connection))
                    {
                        continue;
                    }

                    if (endedSession != null && connection.SessionKey == endedSession)
                    {
                        connection.Deadline = now;
                    }

                    Lobby lobby = GetPlayerLobby(id);
                    if (!CanCheckConnection(lobby))
                    {
                        continue;
                    }

                    if (now >= connection.Deadline)
                    {
                        changes.Add(LeavePlayer(id));
                    }
                    else if (connection.Deadline.HasValue || now - connection.LastSeen >= silence)
                    {
                        MarkDisconnected(id, connection.SessionKey, now);
                        Player player = FindPlayer(lobby.Participants, id);
                        if (player.Presence != PlayerPresence.Offline)
                        {
                            player.Presence = PlayerPresence.Offline;
                            changes.Add(CreateSnapshot(lobby));
                        }
                    }
                }
            }

            return changes;
        }

        public Lobby PrepareLobbyForMatch(int playerId)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(playerId);
                ValidatePlayerIsHost(lobby, playerId);
                ValidateLobbyIsWaiting(lobby);
                if (lobby.Participants.Count < MatchRules.MinimumPlayers)
                {
                    throw new LobbyRuleException(LobbyIssue.InsufficientPlayers);
                }

                foreach (Player player in lobby.Participants)
                {
                    if (_connections.TryGetValue(player.PlayerId, out LobbyConnection connection)
                        && (connection.Deadline.HasValue
                            || DateTime.UtcNow - connection.LastSeen >= silence))
                    {
                        throw new LobbyRuleException(LobbyIssue.Unavailable);
                    }
                }

                lobby.State = LobbyState.Starting;
                return CreateSnapshot(lobby);
            }
        }

        public Lobby ConfirmMatchStarted(int playerId)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(playerId);
                ValidatePlayerIsHost(lobby, playerId);
                if (lobby.State != LobbyState.Starting)
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                lobby.State = LobbyState.InProgress;
                return CreateSnapshot(lobby);
            }
        }

        public void RestoreLobbyAfterMatchStartFailure(int playerId)
        {
            lock (_syncRoot)
            {
                string lobbyCode;
                if (!_playerLobbyCodes.TryGetValue(playerId, out lobbyCode))
                {
                    return;
                }

                Lobby lobby;
                if (!_lobbies.TryGetValue(lobbyCode, out lobby))
                {
                    return;
                }

                if (lobby.Host.PlayerId == playerId && lobby.State == LobbyState.Starting)
                {
                    lobby.State = LobbyState.Waiting;
                }
            }
        }

        public void ReleaseMatch(int lobbyId)
        {
            if (lobbyId <= 0)
            {
                return;
            }

            lock (_syncRoot)
            {
                foreach (Lobby lobby in _lobbies.Values)
                {
                    if (lobby.LobbyId == lobbyId)
                    {
                        RemoveLobby(lobby);
                        break;
                    }
                }
            }
        }

        public Lobby CloseLobby(int playerId)
        {
            lock (_syncRoot)
            {
                Lobby lobby = GetPlayerLobby(playerId);
                ValidatePlayerIsHost(lobby, playerId);
                ValidateLobbyIsWaiting(lobby);
                RemoveLobby(lobby);
                return CreateSnapshot(lobby);
            }
        }

        public List<int> GetChatRecipientIds(int lobbyId, int senderId)
        {
            if (lobbyId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lobbyId));
            }

            if (senderId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(senderId));
            }

            lock (_syncRoot)
            {
                string lobbyCode;
                Lobby lobby;
                if (!_playerLobbyCodes.TryGetValue(senderId, out lobbyCode)
                    || !_lobbies.TryGetValue(lobbyCode, out lobby)
                    || lobby.LobbyId != lobbyId
                    || lobby.State != LobbyState.Waiting)
                {
                    throw new ChatRuleException(ChatIssue.PlayerNotInChat);
                }

                List<int> recipientIds = new List<int>(lobby.Participants.Count);
                foreach (Player participant in lobby.Participants)
                {
                    if (!participant.IsGuest)
                    {
                        recipientIds.Add(participant.PlayerId);
                    }
                }

                return recipientIds;
            }
        }

        private bool CanCheckConnection(Lobby lobby)
        {
            return lobby.State == LobbyState.Waiting
                && !_pendingExpulsions.Contains(lobby.LobbyId);
        }

        private static void ValidatePlayerIsHost(Lobby lobby, int playerId)
        {
            if (lobby.Host.PlayerId != playerId)
            {
                throw new UnauthorizedAccessException();
            }
        }

        private static Player FindPlayer(List<Player> players, int playerId)
        {
            foreach (Player player in players)
            {
                if (player.PlayerId == playerId)
                {
                    return player;
                }
            }

            throw new LobbyRuleException(LobbyIssue.PlayerNotInLobby);
        }

        private static Lobby CreateSnapshot(Lobby lobby)
        {
            List<Player> participants = new List<Player>();
            foreach (Player player in lobby.Participants)
            {
                participants.Add(CopyPlayer(player));
            }

            List<Player> kicked = new List<Player>();
            foreach (Player player in lobby.KickedPlayers)
            {
                kicked.Add(CopyPlayer(player));
            }

            return new Lobby
            {
                LobbyId = lobby.LobbyId,
                LobbyCode = lobby.LobbyCode,
                Host = CopyPlayer(lobby.Host),
                Participants = participants,
                KickedPlayers = kicked,
                Settings = CopySettings(lobby.Settings),
                State = lobby.State
            };
        }

        private static Player CopyPlayer(Player player)
        {
            return new Player
            {
                PlayerId = player.PlayerId,
                Username = player.Username,
                Picture = player.Picture,
                Presence = player.Presence,
                IsGuest = player.IsGuest
            };
        }

        private static LobbySettings CopySettings(LobbySettings settings)
        {
            return new LobbySettings
            {
                MaxPlayers = settings.MaxPlayers,
                TargetPoints = settings.TargetPoints
            };
        }

        private void ValidateLobbyIsWaiting(Lobby lobby)
        {
            if (lobby.State != LobbyState.Waiting || _pendingExpulsions.Contains(lobby.LobbyId))
            {
                throw new LobbyRuleException(LobbyIssue.Unavailable);
            }
        }

        private void ValidatePlayerCanEnterLobby(int playerId)
        {
            if (_playerLobbyCodes.ContainsKey(playerId))
            {
                throw new LobbyRuleException(LobbyIssue.PlayerAlreadyInLobby);
            }
        }

        private Lobby GetRegisteredLobby(string code)
        {
            Lobby lobby;
            if (string.IsNullOrWhiteSpace(code) || !_lobbies.TryGetValue(code.Trim(), out lobby))
            {
                throw new LobbyRuleException(LobbyIssue.NotFound);
            }

            return lobby;
        }

        private Lobby GetPlayerLobby(int playerId)
        {
            string code;
            if (!_playerLobbyCodes.TryGetValue(playerId, out code))
            {
                throw new LobbyRuleException(LobbyIssue.PlayerNotInLobby);
            }

            return GetRegisteredLobby(code);
        }

        private void RemoveLobby(Lobby lobby)
        {
            lobby.State = LobbyState.Closed;
            foreach (Player player in lobby.Participants)
            {
                _connections.Remove(player.PlayerId);
                _playerLobbyCodes.Remove(player.PlayerId);
            }

            _lobbies.Remove(lobby.LobbyCode);
        }

        private string GenerateLobbyCode()
        {
            string code;
            do
            {
                code = Guid.NewGuid()
                    .ToString("N")
                    .Substring(0, LobbyCodeLength)
                    .ToUpperInvariant();
            }
            while (_lobbies.ContainsKey(code));
            return code;
        }

        private sealed class LobbyConnection
        {
            public string SessionKey { get; set; }
            public DateTime LastSeen { get; set; }
            public DateTime? Deadline { get; set; }
        }
    }
}