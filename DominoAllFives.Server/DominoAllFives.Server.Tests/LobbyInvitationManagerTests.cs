using System.Collections.Generic;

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

        [Test]
        public void TryAddInGameInvitation_ValidInvitation_ReturnsTrue()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();

            // Act
            bool added = manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                ReceiverPlayerId);

            // Assert
            Assert.That(added, Is.True);
        }

        [Test]
        public void TryAddInGameInvitation_DuplicateForSameLobby_ReturnsFalse()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                ReceiverPlayerId);

            // Act
            bool addedAgain = manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                ReceiverPlayerId);

            // Assert
            Assert.That(addedAgain, Is.False);
        }

        [Test]
        public void GetForReceiver_AddedInvitation_ReturnsMatchingLobbyCode()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                ReceiverPlayerId);

            // Act
            List<LobbyInvitation> invitations = manager.GetForReceiver(ReceiverPlayerId);

            // Assert
            Assert.That(invitations[0].LobbyCode, Is.EqualTo(LobbyCode));
        }

        [Test]
        public void TryMarkOfflineInvited_FirstTime_MarksPlayerAsInvited()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();

            // Act
            manager.TryMarkOfflineInvited(LobbyId, ReceiverPlayerId);
            HashSet<int> invitedPlayers = manager.GetInvitedPlayerIds(LobbyId);

            // Assert
            Assert.That(invitedPlayers.Contains(ReceiverPlayerId), Is.True);
        }

        [Test]
        public void TryMarkOfflineInvited_AlreadyInvited_ReturnsFalse()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.TryMarkOfflineInvited(LobbyId, ReceiverPlayerId);

            // Act
            bool markedAgain = manager.TryMarkOfflineInvited(LobbyId, ReceiverPlayerId);

            // Assert
            Assert.That(markedAgain, Is.False);
        }

        [Test]
        public void UnmarkOfflineInvited_MarkedPlayer_AllowsRetryingInvitation()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.TryMarkOfflineInvited(LobbyId, ReceiverPlayerId);

            // Act
            manager.UnmarkOfflineInvited(LobbyId, ReceiverPlayerId);
            bool markedAfterUnmark = manager.TryMarkOfflineInvited(
                LobbyId,
                ReceiverPlayerId);

            // Assert
            Assert.That(markedAfterUnmark, Is.True);
        }

        [Test]
        public void RemoveForReceiverAndLobby_ExistingInvitation_ClearsReceiverPendingList()
        {
            // Arrange
            LobbyInvitationManager manager = new LobbyInvitationManager();
            manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                ReceiverPlayerId);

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
            manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                ReceiverPlayerId);
            manager.TryAddInGameInvitation(
                LobbyId,
                LobbyCode,
                SenderUsername,
                null,
                SecondReceiverPlayerId);

            // Act
            manager.RemoveForLobby(LobbyId);
            int remainingCount = manager.GetForReceiver(ReceiverPlayerId).Count
                + manager.GetForReceiver(SecondReceiverPlayerId).Count;

            // Assert
            Assert.That(remainingCount, Is.EqualTo(0));
        }
    }
}