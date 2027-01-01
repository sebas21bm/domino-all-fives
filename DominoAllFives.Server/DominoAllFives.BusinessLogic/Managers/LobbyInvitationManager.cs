using System;
using System.Collections.Generic;

using DominoAllFives.Contracts.Domain;

namespace DominoAllFives.BusinessLogic.Managers
{
    /// <summary>Identifies a single delivery attempt even if the player rejoins.</summary>
    internal sealed class InvitationReservation
    {
        internal int LobbyId { get; }
        internal int ReceiverId { get; }
        internal bool InGame { get; }

        internal InvitationReservation(int lobbyId, int receiverId, bool inGame)
        {
            if (lobbyId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lobbyId));
            }

            if (receiverId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(receiverId));
            }

            LobbyId = lobbyId;
            ReceiverId = receiverId;
            InGame = inGame;
        }
    }

    /// <summary>
    /// Manages active lobby invitations in memory for waiting lobbies.
    /// </summary>
    public sealed class LobbyInvitationManager
    {
        private static readonly LobbyInvitationManager instance = new LobbyInvitationManager();

        private readonly object _syncRoot = new object();
        private readonly Dictionary<int, Dictionary<int, LobbyInvitation>> _invitationsByReceiver =
            new Dictionary<int, Dictionary<int, LobbyInvitation>>();
        private readonly Dictionary<int, Dictionary<int, InvitationReservation>>
            _reservationsByLobby = new Dictionary<int, Dictionary<int, InvitationReservation>>();

        public static LobbyInvitationManager Instance
        {
            get
            {
                return instance;
            }
        }

        internal bool Register(InvitationReservation reservation, LobbyInvitation invitation)
        {
            if (reservation == null)
            {
                throw new ArgumentNullException(nameof(reservation));
            }

            if (invitation == null
                || string.IsNullOrWhiteSpace(invitation.LobbyCode)
                || string.IsNullOrWhiteSpace(invitation.SenderUsername))
            {
                throw new ArgumentException(nameof(invitation));
            }

            lock (_syncRoot)
            {
                if (!_reservationsByLobby.TryGetValue(
                    reservation.LobbyId, out Dictionary<int, InvitationReservation> players))
                {
                    players = new Dictionary<int, InvitationReservation>();
                    _reservationsByLobby.Add(reservation.LobbyId, players);
                }

                if (players.ContainsKey(reservation.ReceiverId))
                {
                    return false;
                }

                players.Add(reservation.ReceiverId, reservation);
                if (reservation.InGame)
                {
                    AddForReceiver(reservation, invitation);
                }

                return true;
            }
        }

        private void AddForReceiver(InvitationReservation reservation, LobbyInvitation invitation)
        {
            if (!_invitationsByReceiver.TryGetValue(
                reservation.ReceiverId, out Dictionary<int, LobbyInvitation> pending))
            {
                pending = new Dictionary<int, LobbyInvitation>();
                _invitationsByReceiver.Add(reservation.ReceiverId, pending);
            }

            pending.Add(reservation.LobbyId, CopyInvitation(invitation));
        }

        internal void ReleaseEmailReservation(InvitationReservation reservation)
        {
            lock (_syncRoot)
            {
                if (!reservation.InGame && _reservationsByLobby.TryGetValue(
                    reservation.LobbyId, out Dictionary<int, InvitationReservation> players)
                    && players.TryGetValue(
                        reservation.ReceiverId, out InvitationReservation current)
                    && ReferenceEquals(current, reservation))
                {
                    RemoveReservation(reservation.LobbyId, reservation.ReceiverId, players);
                }
            }
        }

        public HashSet<int> GetInvitedPlayerIds(int lobbyId)
        {
            lock (_syncRoot)
            {
                if (_reservationsByLobby.TryGetValue(
                    lobbyId, out Dictionary<int, InvitationReservation> players))
                {
                    return new HashSet<int>(players.Keys);
                }

                return new HashSet<int>();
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
                RemovePendingInvitation(lobbyId, receiverPlayerId);
                if (_reservationsByLobby.TryGetValue(
                    lobbyId, out Dictionary<int, InvitationReservation> players))
                {
                    RemoveReservation(lobbyId, receiverPlayerId, players);
                }
            }
        }

        private void RemoveReservation(
            int lobbyId, int receiverId, Dictionary<int, InvitationReservation> players)
        {
            players.Remove(receiverId);
            if (players.Count == 0)
            {
                _reservationsByLobby.Remove(lobbyId);
            }
        }

        private void RemovePendingInvitation(int lobbyId, int receiverId)
        {
            if (_invitationsByReceiver.TryGetValue(
                receiverId, out Dictionary<int, LobbyInvitation> pending))
            {
                pending.Remove(lobbyId);
                if (pending.Count == 0)
                {
                    _invitationsByReceiver.Remove(receiverId);
                }
            }
        }

        public void RemoveForLobby(int lobbyId)
        {
            lock (_syncRoot)
            {
                if (!_reservationsByLobby.TryGetValue(
                    lobbyId, out Dictionary<int, InvitationReservation> players))
                {
                    return;
                }

                foreach (int receiverId in players.Keys)
                {
                    RemovePendingInvitation(lobbyId, receiverId);
                }

                _reservationsByLobby.Remove(lobbyId);
            }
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