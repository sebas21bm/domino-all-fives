using System;
using System.Threading.Tasks;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Server.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class LobbyManagerTests
    {
        [Test]
        public void CreateLobby_ValidSettings_ReturnsHostSnapshot()
        {
            // Arrange
            LobbyController controller = CreateController();
            // Act
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            // Assert
            Assert.That(
                new object[]
                {
                    lobby.LobbyCode.Length,
                    lobby.Participants.Count,
                    lobby.Host.PlayerId,
                    lobby.State
                },
                Is.EqualTo(new object[] { 6, 1, 1, LobbyState.Waiting }));
        }

        [Test]
        public void CreateLobby_PlayerAlreadyInLobby_ThrowsSpecificIssue()
        {
            // Arrange
            LobbyController controller = CreateController();
            controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            // Act
            TestDelegate createLobby = () => controller.CreateLobby(
                CreatePlayer(1),
                CreateSettings(4, 100));
            // Assert
            Assert.That(
                createLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue").EqualTo(LobbyIssue.PlayerAlreadyInLobby));
        }

        [Test]
        public void JoinLobby_AvailableLobby_AddsPlayer()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            // Act
            Lobby joined = controller.JoinLobby(CreatePlayer(2), lobby.LobbyCode.ToLowerInvariant());
            // Assert
            Assert.That(joined.Participants.Count, Is.EqualTo(2));
        }

        [Test]
        public void JoinLobby_FullLobby_ThrowsSpecificIssue()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            controller.JoinLobby(CreatePlayer(2), lobby.LobbyCode);
            // Act
            TestDelegate joinLobby = () => controller.JoinLobby(CreatePlayer(3), lobby.LobbyCode);
            // Assert
            Assert.That(
                joinLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue").EqualTo(LobbyIssue.Full));
        }

        [Test]
        public void PrepareLobbyForMatch_InsufficientPlayers_ThrowsSpecificIssue()
        {
            // Arrange
            LobbyController controller = CreateController();
            controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 150));
            // Act
            TestDelegate prepareLobby = () => controller.PrepareLobbyForMatch(1);
            // Assert
            Assert.That(
                prepareLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue").EqualTo(LobbyIssue.InsufficientPlayers));
        }

        [Test]
        public void PrepareLobbyForMatch_NonHost_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = CreateLobbyWithTwoPlayers(controller);
            // Act
            TestDelegate prepareLobby = () => controller.PrepareLobbyForMatch(
                lobby.Participants[1].PlayerId);
            // Assert
            Assert.Throws<UnauthorizedAccessException>(prepareLobby);
        }

        [Test]
        public void PrepareLobbyForMatch_ValidLobby_ChangesStateToStarting()
        {
            // Arrange
            LobbyController controller = CreateController();
            CreateLobbyWithTwoPlayers(controller);
            // Act
            Lobby lobby = controller.PrepareLobbyForMatch(1);
            // Assert
            Assert.That(lobby.State, Is.EqualTo(LobbyState.Starting));
        }

        [Test]
        public void ConfirmMatchStarted_StartingLobby_ChangesStateToInProgress()
        {
            // Arrange
            LobbyController controller = CreateController();
            CreateLobbyWithTwoPlayers(controller);
            controller.PrepareLobbyForMatch(1);
            // Act
            Lobby lobby = controller.ConfirmMatchStarted(1);
            // Assert
            Assert.That(lobby.State, Is.EqualTo(LobbyState.InProgress));
        }

        [Test]
        public void RestoreLobbyAfterMatchStartFailure_StartingLobby_RestoresWaitingState()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = CreateLobbyWithTwoPlayers(controller);
            controller.PrepareLobbyForMatch(1);
            // Act
            controller.RestoreLobbyAfterMatchStartFailure(1);
            // Assert
            Assert.That(
                controller.GetLobby(lobby.LobbyCode).State,
                Is.EqualTo(LobbyState.Waiting));
        }

        [Test]
        public void LeaveLobby_HostLeaves_ClosesLobby()
        {
            // Arrange
            LobbyController controller = CreateController();
            CreateLobbyWithTwoPlayers(controller);
            // Act
            Lobby lobby = controller.LeaveLobby(1);
            // Assert
            Assert.That(lobby.State, Is.EqualTo(LobbyState.Closed));
        }

        [Test]
        public void GetLobby_ReturnedSnapshotChanges_PreservesStoredLobby()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            Lobby snapshot = controller.GetLobby(lobby.LobbyCode);
            snapshot.Participants.Clear();
            // Act
            Lobby storedLobby = controller.GetLobby(lobby.LobbyCode);
            // Assert
            Assert.That(storedLobby.Participants.Count, Is.EqualTo(1));
        }

        [Test]
        public void KickPlayer_InvalidRequests_DoNotPersist()
        {
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            Action<Player> persist = player => Assert.Fail("Invalid expulsion reached persistence.");

            Assert.Throws<UnauthorizedAccessException>(() => manager.KickPlayer(2, lobby.LobbyId, 1, persist));
            Assert.That(Assert.Throws<LobbyRuleException>(() =>
                manager.KickPlayer(1, lobby.LobbyId, 1, persist)).Issue,
                Is.EqualTo(LobbyIssue.SelfExpulsionNotAllowed));

            manager.LeavePlayer(2);
            Assert.That(Assert.Throws<LobbyRuleException>(() =>
                manager.KickPlayer(1, lobby.LobbyId, 2, persist)).Issue,
                Is.EqualTo(LobbyIssue.PlayerNotInLobby));
        }

        [Test]
        public void KickPlayer_PersistenceFails_RetainsMembershipAndAllowsStart()
        {
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);

            Assert.Throws<InvalidOperationException>(() => manager.KickPlayer(
                1, lobby.LobbyId, 2,
                player => throw new InvalidOperationException("Persistence failed."),
                snapshot => Assert.Fail("Uncommitted expulsion was published.")));
            Assert.That(manager.PrepareLobbyForMatch(1).Participants.Count, Is.EqualTo(2));
            Assert.That(manager.GetLobby(lobby.LobbyCode).KickedPlayers, Is.Empty);
            Assert.That(Assert.Throws<LobbyRuleException>(() =>
                manager.KickPlayer(1, lobby.LobbyId, 2, player => Assert.Fail())).Issue,
                Is.EqualTo(LobbyIssue.Unavailable));
        }

        [Test]
        public void KickPlayer_WhilePersisting_ExcludesStartAndLeaveAndPersistsOnce()
        {
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            int writes = 0;

            Lobby updated = manager.KickPlayer(1, lobby.LobbyId, 2, player =>
            {
                writes++;
                Task competingOperations = Task.Run(() =>
                {
                    Assert.That(Assert.Throws<LobbyRuleException>(() =>
                        manager.PrepareLobbyForMatch(1)).Issue, Is.EqualTo(LobbyIssue.Unavailable));
                    Assert.That(Assert.Throws<LobbyRuleException>(() =>
                        manager.LeavePlayer(2)).Issue, Is.EqualTo(LobbyIssue.Unavailable));
                    Assert.That(Assert.Throws<LobbyRuleException>(() =>
                        manager.KickPlayer(1, lobby.LobbyId, 2, target => Assert.Fail())).Issue,
                        Is.EqualTo(LobbyIssue.Unavailable));
                    manager.CreateLobby(CreatePlayer(4), CreateSettings(2, 100));
                });
                Assert.That(competingOperations.Wait(TimeSpan.FromSeconds(5)), Is.True);
            });

            Assert.That(Assert.Throws<LobbyRuleException>(() =>
                manager.KickPlayer(1, lobby.LobbyId, 2, target => writes++)).Issue,
                Is.EqualTo(LobbyIssue.PlayerNotInLobby));
            Assert.That(Assert.Throws<LobbyRuleException>(() =>
                manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode)).Issue,
                Is.EqualTo(LobbyIssue.PlayerExpelled));
            Assert.That(manager.JoinPlayer(CreatePlayer(3), lobby.LobbyCode).Participants.Count, Is.EqualTo(2));
            Assert.That((updated.Participants.Count, updated.KickedPlayers[0].PlayerId, writes),
                Is.EqualTo((1, 2, 1)));
        }

        [Test]
        public void GetChatRecipientIds_PlayerLeft_ReturnsOnlyCurrentMembers()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.JoinPlayer(CreatePlayer(3), lobby.LobbyCode);
            manager.LeavePlayer(2);

            // Act
            var recipients = manager.GetChatRecipientIds(lobby.LobbyId, 3);

            // Assert
            Assert.That(recipients, Is.EquivalentTo(new[] { 1, 3 }));
        }

        [Test]
        public void GetChatRecipientIds_FormerMember_RejectsSender()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.LeavePlayer(2);

            // Act
            TestDelegate send = () => manager.GetChatRecipientIds(lobby.LobbyId, 2);

            // Assert
            Assert.That(send, Throws.TypeOf<ChatRuleException>()
                .With.Property("Issue").EqualTo(ChatIssue.PlayerNotInChat));
        }

        [Test]
        public void CreateLobby_Guest_CannotBecomeHost()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Player guest = CreateGuest();

            // Act
            TestDelegate create = () => manager.CreateLobby(guest, CreateSettings(2, 100));

            // Assert
            Assert.That(create, Throws.TypeOf<UnauthorizedAccessException>());
        }

        [Test]
        public void GetChatRecipientIds_MixedLobby_ExcludesGuests()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreateGuest(), lobby.LobbyCode);

            // Act
            var recipients = manager.GetChatRecipientIds(lobby.LobbyId, 1);

            // Assert
            Assert.That(recipients, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void JoinPlayer_ExpelledGuest_CannotReturnToSameLobby()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            Player guest = CreateGuest();
            manager.JoinPlayer(guest, lobby.LobbyCode);
            manager.KickPlayer(1, lobby.LobbyId, guest.PlayerId, player => { });

            // Act
            TestDelegate join = () => manager.JoinPlayer(guest, lobby.LobbyCode);

            // Assert
            Assert.That(join, Throws.TypeOf<LobbyRuleException>()
                .With.Property("Issue").EqualTo(LobbyIssue.PlayerExpelled));
        }

        [TestCase(1, LobbyState.Closed)]
        [TestCase(2, LobbyState.Waiting)]
        public void CheckConnections_DeadlineReached_ReleasesSeat(int id, LobbyState state)
        {
            // Arrange
            var manager = new LobbyManager();
            Lobby lobby = CreateLobbyWithTwoPlayers(new LobbyController(manager));
            DateTime now = DateTime.UtcNow;
            manager.TrackConnection(id, lobby.LobbyId, "session", now);
            manager.MarkDisconnected(id, "session", now);
            manager.CheckConnections(now.AddSeconds(1));

            // Act
            var changes = manager.CheckConnections(now.AddSeconds(45));

            // Assert
            Assert.That(changes.Count, Is.EqualTo(1));
            Assert.That(changes[0].State, Is.EqualTo(state));
            Assert.That(manager.RenewConnection(id, lobby.LobbyId, "session", now.AddSeconds(45), out _), Is.False);
        }

        [Test]
        public void RenewConnection_BeforeDeadline_RequiresOriginalSession()
        {
            // Arrange
            var manager = new LobbyManager();
            Lobby lobby = CreateLobbyWithTwoPlayers(new LobbyController(manager));
            DateTime now = DateTime.UtcNow;
            manager.TrackConnection(2, lobby.LobbyId, "session", now);
            manager.MarkDisconnected(2, "session", now);
            manager.CheckConnections(now.AddSeconds(1));

            // Act
            bool rejected = manager.RenewConnection(2, lobby.LobbyId, "other", now.AddSeconds(43), out _);
            bool restored = manager.RenewConnection(2, lobby.LobbyId, "session", now.AddSeconds(44), out Lobby snapshot);

            // Assert
            Assert.That(rejected, Is.False);
            Assert.That(restored, Is.True);
            Assert.That(snapshot.Participants.Count, Is.EqualTo(2));
            Assert.That(manager.CheckConnections(now.AddSeconds(45)), Is.Empty);
        }

        [TestCase(false, LobbyIssue.Full)]
        [TestCase(true, LobbyIssue.AlreadyStarted)]
        public void JoinLobby_FullOrInProgress_ReturnsSpecificIssue(bool started, LobbyIssue expected)
        {
            // Arrange
            var controller = CreateController();
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            controller.JoinLobby(CreatePlayer(2), lobby.LobbyCode);
            if (started)
            {
                controller.PrepareLobbyForMatch(1);
                controller.ConfirmMatchStarted(1);
            }

            // Act
            TestDelegate join = () => controller.JoinLobby(CreatePlayer(3), lobby.LobbyCode);

            // Assert
            Assert.That(join, Throws.TypeOf<LobbyRuleException>().With.Property("Issue").EqualTo(expected));
        }

        [Test]
        public void FinishMatch_UnexpectedSaveFailure_ReleasesAllParticipants()
        {
            // Arrange
            var manager = new LobbyManager();
            var controller = new LobbyController(manager);
            Lobby lobby = CreateLobbyWithTwoPlayers(controller);
            var publisher = new MatchEventPublisher(new MatchCallbackRegistry(),
                NullLogger<MatchEventPublisher>.Instance);
            publisher.MatchEnded += manager.ReleaseMatch;

            // Act
            publisher.FinishMatch(lobby.LobbyId, () => throw new InvalidOperationException());

            // Assert
            Assert.That(CreateLobbyWithTwoPlayers(controller).Participants.Count, Is.EqualTo(2));
        }

        private static Player CreateGuest()
        {
            return new Player { PlayerId = -1, Username = "GUEST_1", IsGuest = true };
        }

        private static Lobby CreateLobbyWithTwoPlayers(LobbyController controller)
        {
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            return controller.JoinLobby(CreatePlayer(2), lobby.LobbyCode);
        }

        private static LobbyController CreateController()
        {
            return new LobbyController(new LobbyManager());
        }

        private static LobbySettings CreateSettings(int maximumPlayers, int targetPoints)
        {
            return new LobbySettings
            {
                MaxPlayers = maximumPlayers,
                TargetPoints = targetPoints
            };
        }

        private static Player CreatePlayer(int playerId)
        {
            return new Player
            {
                PlayerId = playerId,
                Username = "Player" + playerId,
                Picture = ProfilePicture.FromStoredContent(new byte[0]),
                Presence = PlayerPresence.Online
            };
        }
    }
}
