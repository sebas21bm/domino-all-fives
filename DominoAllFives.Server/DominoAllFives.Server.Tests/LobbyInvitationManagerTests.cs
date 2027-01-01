using System.Collections.Generic;

using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class LobbyInvitationManagerTests
    {
        private const int LobbyId = 10;
        private const int ReceiverPlayerId = 20;
        private const int SecondReceiverPlayerId = 21;
        private const string LobbyCode = "ABC123";
        private const string SenderUsername = "HostUser";

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void ReserveInvitation_WaitingLobby_QueuesOnlyInGameDelivery(
            bool online, int expectedCount)
        {
            // Arrange
            LobbyManager lobbies = new LobbyManager();
            LobbyInvitationManager invitations = new LobbyInvitationManager();
            Player host = new Player { PlayerId = 1, Username = SenderUsername };
            LobbySettings settings = new LobbySettings { MaxPlayers = 4, TargetPoints = 100 };
            Lobby lobby = lobbies.CreateLobby(host, settings);
            InvitationReservation reservation = new InvitationReservation(
                lobby.LobbyId, ReceiverPlayerId, online);

            // Act
            bool reserved = lobbies.ReserveInvitation(host.PlayerId, reservation, invitations);

            // Assert
            Assert.That((reserved, invitations.GetForReceiver(ReceiverPlayerId).Count),
                Is.EqualTo((true, expectedCount)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReserveInvitation_MatchStarting_RejectsLateRequest(bool online)
        {
            // Arrange
            LobbyManager lobbies = new LobbyManager();
            LobbyInvitationManager invitations = new LobbyInvitationManager();
            Player host = new Player { PlayerId = 1, Username = SenderUsername };
            LobbySettings settings = new LobbySettings { MaxPlayers = 4, TargetPoints = 100 };
            Lobby lobby = lobbies.CreateLobby(host, settings);
            Player member = new Player { PlayerId = SecondReceiverPlayerId, Username = "Member" };
            lobbies.JoinPlayer(member, lobby.LobbyCode);
            lobbies.PrepareLobbyForMatch(host.PlayerId);
            InvitationReservation reservation = new InvitationReservation(
                lobby.LobbyId, ReceiverPlayerId, online);

            // Act
            void Reserve()
            {
                lobbies.ReserveInvitation(host.PlayerId, reservation, invitations);
            }

            // Assert
            Assert.Throws<LobbyRuleException>(Reserve);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReserveInvitation_HostReplacedLobby_RejectsOldSnapshot(bool online)
        {
            // Arrange
            LobbyManager lobbies = new LobbyManager();
            LobbyInvitationManager invitations = new LobbyInvitationManager();
            Player host = new Player { PlayerId = 1, Username = SenderUsername };
            LobbySettings settings = new LobbySettings { MaxPlayers = 4, TargetPoints = 100 };
            Lobby snapshot = lobbies.CreateLobby(host, settings);
            lobbies.CloseLobby(host.PlayerId);
            lobbies.CreateLobby(host, settings);

            InvitationReservation reservation = new InvitationReservation(
                snapshot.LobbyId, ReceiverPlayerId, online);

            // Act
            void Reserve()
            {
                lobbies.ReserveInvitation(host.PlayerId, reservation, invitations);
            }

            // Assert
            Assert.Throws<LobbyRuleException>(Reserve);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReserveInvitation_RecipientAlreadyJoined_DoesNotRecreateInvite(bool online)
        {
            // Arrange
            LobbyManager lobbies = new LobbyManager();
            LobbyInvitationManager invitations = new LobbyInvitationManager();
            Player host = new Player { PlayerId = 1, Username = SenderUsername };
            LobbySettings settings = new LobbySettings { MaxPlayers = 4, TargetPoints = 100 };
            Lobby snapshot = lobbies.CreateLobby(host, settings);
            Player receiver = new Player { PlayerId = ReceiverPlayerId, Username = "Player" };
            lobbies.JoinPlayer(receiver, snapshot.LobbyCode);

            InvitationReservation reservation = new InvitationReservation(
                snapshot.LobbyId, ReceiverPlayerId, online);

            // Act
            void Reserve()
            {
                lobbies.ReserveInvitation(host.PlayerId, reservation, invitations);
            }

            // Assert
            Assert.Throws<LobbyRuleException>(Reserve);
        }

        [Test]
        public void GetForReceiver_PictureMutatedAfterRegistration_PreservesOriginalBytes()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            LobbyInvitation invitation = CreateInvitation();
            invitation.SenderPicture = new byte[] { 1 };
            manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), invitation);

            // Act
            invitation.SenderPicture[0] = 2;
            List<LobbyInvitation> pending = manager.GetForReceiver(ReceiverPlayerId);

            // Assert
            Assert.That(pending[0].SenderPicture, Is.EqualTo(new byte[] { 1 }));
        }

        [Test]
        public void Register_ValidInvitation_ReturnsTrue()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();

            // Act
            bool added = manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), CreateInvitation());

            // Assert
            Assert.That(added, Is.True);
        }

        [Test]
        public void Register_DuplicateForSameLobby_ReturnsFalse()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), CreateInvitation());

            // Act
            bool addedAgain = manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), CreateInvitation());

            // Assert
            Assert.That(addedAgain, Is.False);
        }

        [Test]
        public void GetForReceiver_AddedInvitation_ReturnsMatchingLobbyCode()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), CreateInvitation());

            // Act
            List<LobbyInvitation> invitations = manager.GetForReceiver(ReceiverPlayerId);

            // Assert
            Assert.That(invitations[0].LobbyCode, Is.EqualTo(LobbyCode));
        }

        [Test]
        public void Register_EmailFirstTime_MarksPlayerAsInvited()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();

            // Act
            manager.Register(CreateEmailReservation(), CreateInvitation());
            HashSet<int> invitedPlayers = manager.GetInvitedPlayerIds(LobbyId);

            // Assert
            Assert.That(invitedPlayers.Contains(ReceiverPlayerId), Is.True);
        }

        [Test]
        public void Register_EmailAlreadyInvited_ReturnsFalse()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.Register(CreateEmailReservation(), CreateInvitation());

            // Act
            bool markedAgain = manager.Register(
                CreateEmailReservation(), CreateInvitation());

            // Assert
            Assert.That(markedAgain, Is.False);
        }

        [Test]
        public void ReleaseEmailReservation_MarkedPlayer_AllowsRetryingInvitation()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            InvitationReservation reservation = CreateEmailReservation();
            manager.Register(reservation, CreateInvitation());

            // Act
            manager.ReleaseEmailReservation(reservation);
            bool registeredAgain = manager.Register(
                CreateEmailReservation(), CreateInvitation());

            // Assert
            Assert.That(registeredAgain, Is.True);
        }

        [Test]
        public void RemoveForReceiverAndLobby_ExistingInvitation_ClearsReceiverPendingList()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), CreateInvitation());

            // Act
            manager.RemoveForReceiverAndLobby(ReceiverPlayerId, LobbyId);
            List<LobbyInvitation> invitations = manager.GetForReceiver(ReceiverPlayerId);

            // Assert
            Assert.That(invitations.Count, Is.EqualTo(0));
        }

        [Test]
        public void RemoveForLobby_MultipleReceivers_ClearsAllInvitationsForLobby()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.Register(
                new InvitationReservation(LobbyId, ReceiverPlayerId, true), CreateInvitation());
            manager.Register(
                new InvitationReservation(LobbyId, SecondReceiverPlayerId, true),
                CreateInvitation());

            // Act
            manager.RemoveForLobby(LobbyId);
            int remainingCount = manager.GetForReceiver(ReceiverPlayerId).Count
                + manager.GetForReceiver(SecondReceiverPlayerId).Count;

            // Assert
            Assert.That(remainingCount, Is.EqualTo(0));
        }

        [Test]
        public void ReleaseEmailReservation_LateFailure_KeepsReplacement()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            InvitationReservation previous = CreateEmailReservation();
            manager.Register(previous, CreateInvitation());
            manager.RemoveForReceiverAndLobby(ReceiverPlayerId, LobbyId);
            manager.Register(CreateEmailReservation(), CreateInvitation());

            // Act
            manager.ReleaseEmailReservation(previous);

            // Assert
            Assert.That(manager.GetInvitedPlayerIds(LobbyId), Does.Contain(ReceiverPlayerId));
        }

        private static InvitationReservation CreateEmailReservation()
        {
            return new InvitationReservation(LobbyId, ReceiverPlayerId, false);
        }

        private static LobbyInvitation CreateInvitation()
        {
            return new LobbyInvitation
            {
                LobbyCode = LobbyCode,
                SenderUsername = SenderUsername
            };
        }
    }
}