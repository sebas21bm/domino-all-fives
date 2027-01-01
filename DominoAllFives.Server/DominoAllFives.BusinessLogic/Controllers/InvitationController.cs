using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;

using DominoAllFives.BusinessLogic.Email;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using PlayerModel = DominoAllFives.Contracts.Domain.Player;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>
    /// Coordinates friend eligibility and lobby invitation delivery.
    /// </summary>
    public sealed class InvitationController
    {
        private const string InvitationSubject = "Domino All Fives";

        private readonly LobbyManager _lobbyManager;
        private readonly LobbyInvitationManager _invitationManager;
        private readonly SocialController _socialController;

        public InvitationController(
            LobbyManager lobbyManager,
            LobbyInvitationManager invitationManager,
            ProfilePictureStorage pictureStorage)
        {
            _lobbyManager = lobbyManager
                ?? throw new ArgumentNullException(nameof(lobbyManager));
            _invitationManager = invitationManager
                ?? throw new ArgumentNullException(nameof(invitationManager));
            _socialController = new SocialController(pictureStorage);
        }

        public List<InvitableFriend> GetInvitableFriends(int hostPlayerId)
        {
            Lobby lobby = _lobbyManager.GetLobbyForInvitation(hostPlayerId);
            SocialPlayer[] friends = _socialController.GetEligibleFriends(hostPlayerId);
            HashSet<int> unavailableIds = BuildUnavailablePlayerIds(lobby);
            HashSet<int> invitedIds = _invitationManager.GetInvitedPlayerIds(lobby.LobbyId);

            List<InvitableFriend> result = new List<InvitableFriend>();
            foreach (SocialPlayer friend in friends)
            {
                if (unavailableIds.Contains(friend.IdPlayer))
                {
                    continue;
                }

                result.Add(new InvitableFriend
                {
                    PlayerId = friend.IdPlayer,
                    Username = friend.Username,
                    Picture = friend.Picture,
                    IsOnline = friend.IsOnline,
                    IsInvited = invitedIds.Contains(friend.IdPlayer)
                });
            }

            return result;
        }

        public bool SendInvitation(int hostPlayerId, int targetPlayerId)
        {
            if (targetPlayerId <= 0 || targetPlayerId == hostPlayerId)
            {
                throw new LobbyRuleException(LobbyIssue.Unavailable);
            }

            Lobby lobby = _lobbyManager.GetLobbyForInvitation(hostPlayerId);
            LobbyManager.ValidateTargetInLobby(lobby, targetPlayerId);
            string targetEmail = GetEligibleFriendEmail(hostPlayerId, targetPlayerId);

            bool online = SessionManager.GetPresence(targetPlayerId) == PlayerPresence.Online;
            if (!online && string.IsNullOrWhiteSpace(targetEmail))
            {
                throw new LobbyRuleException(LobbyIssue.Unavailable);
            }

            InvitationReservation reservation = new InvitationReservation(
                lobby.LobbyId, targetPlayerId, online);
            if (!_lobbyManager.ReserveInvitation(hostPlayerId, reservation, _invitationManager))
            {
                return false;
            }

            if (!online)
            {
                SendInvitationEmail(lobby.LobbyCode, reservation, targetEmail);
            }

            return true;
        }

        private void SendInvitationEmail(
            string lobbyCode, InvitationReservation reservation, string targetEmail)
        {
            bool sent = false;
            try
            {
                MailAddress recipient = new MailAddress(targetEmail.Trim());
                GmailTransport transport = new GmailTransport();
                transport.Send(recipient, InvitationSubject, lobbyCode);
                sent = true;
            }
            finally
            {
                if (!sent)
                {
                    _invitationManager.ReleaseEmailReservation(reservation);
                }
            }
        }

        private static HashSet<int> BuildUnavailablePlayerIds(Lobby lobby)
        {
            HashSet<int> unavailable = new HashSet<int>();
            foreach (PlayerModel participant in lobby.Participants)
            {
                unavailable.Add(participant.PlayerId);
            }

            foreach (PlayerModel kicked in lobby.KickedPlayers)
            {
                unavailable.Add(kicked.PlayerId);
            }

            return unavailable;
        }

        private static string GetEligibleFriendEmail(int hostPlayerId, int targetPlayerId)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                SocialRepository socialRepository = new SocialRepository(context);
                if (!socialRepository.AreFriends(hostPlayerId, targetPlayerId))
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                string email = context.Player
                    .Where(player => player.IdPlayer == targetPlayerId
                        && !player.IsDeleted
                        && !player.IsGuest
                        && !player.IsBanned)
                    .Select(player => player.Email)
                    .FirstOrDefault();

                if (email == null)
                {
                    throw new LobbyRuleException(LobbyIssue.Unavailable);
                }

                return email;
            }
        }
    }
}