using System;
using System.Collections.Generic;
using System.Reflection;
using System.ServiceModel;

using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class LobbyManagerTests
    {
        [Test]
        public void LobbyContract_Operations_OnlyOpenCanStartSession()
        {
            // Arrange
            Type contract = typeof(ILobbyService);

            // Act
            List<string> initiating = new List<string>();
            foreach (MethodInfo method in contract.GetMethods())
            {
                if (method.GetCustomAttribute<OperationContractAttribute>().IsInitiating)
                {
                    initiating.Add(method.Name);
                }
            }

            // Assert
            Assert.That(initiating, Is.EqualTo(new[] { nameof(ILobbyService.OpenLobbySession) }));
        }

        [Test]
        public void SocialContract_IndependentCalls_CanOpenTheirOwnChannels()
        {
            // Arrange
            Type contract = typeof(ISocialService);

            // Act
            List<string> dependent = new List<string>();
            foreach (MethodInfo method in contract.GetMethods())
            {
                if (!method.GetCustomAttribute<OperationContractAttribute>().IsInitiating)
                {
                    dependent.Add(method.Name);
                }
            }

            // Assert
            Assert.That(dependent, Is.Empty);
        }

        [Test]
        public void LobbyContract_Invitations_ExposesOnlyPlayerBasedDelivery()
        {
            // Arrange
            string operation = nameof(IInvitationService.SendLobbyInvitation);

            // Act
            MethodInfo legacy = typeof(ILobbyService).GetMethod(operation);
            MethodInfo active = typeof(IInvitationService).GetMethod(
                operation, new[] { typeof(string), typeof(int) });

            // Assert
            Assert.That((legacy == null, active != null), Is.EqualTo((true, true)));
        }

        [TestCase(2, 100)]
        [TestCase(3, 150)]
        [TestCase(4, 200)]
        [TestCase(4, 250)]
        public void CreateLobby_AllowedTarget_PreservesSettings(int players, int points)
        {
            // Arrange
            LobbyController controller = CreateController();
            LobbySettings settings = CreateSettings(players, points);

            // Act
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), settings);

            // Assert
            Assert.That((lobby.Settings.MaxPlayers, lobby.Settings.TargetPoints),
                Is.EqualTo((players, points)));
        }

        [TestCase(99)]
        [TestCase(125)]
        [TestCase(251)]
        public void CreateLobby_UnsupportedTarget_RejectsPoints(int points)
        {
            // Arrange
            LobbyController controller = CreateController();
            LobbySettings settings = CreateSettings(2, points);

            // Act
            void CreateLobby()
            {
                controller.CreateLobby(CreatePlayer(1), settings);
            }

            // Assert
            Assert.That(CreateLobby, Throws.TypeOf<LobbyRuleException>()
                .With.Property(nameof(LobbyRuleException.Issue))
                .EqualTo(LobbyIssue.InvalidTargetPoints));
        }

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
            void CreateLobby()
            {
                controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));
            }

            // Assert
            Assert.That(
                CreateLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.PlayerAlreadyInLobby));
        }

        [Test]
        public void JoinLobby_AvailableLobby_AddsPlayer()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 100));

            // Act
            Lobby joined = controller.JoinLobby(
                CreatePlayer(2),
                lobby.LobbyCode.ToLowerInvariant());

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
            void JoinLobby()
            {
                controller.JoinLobby(CreatePlayer(3), lobby.LobbyCode);
            }

            // Assert
            Assert.That(
                JoinLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.Full));
        }

        [Test]
        public void PrepareLobbyForMatch_InsufficientPlayers_ThrowsSpecificIssue()
        {
            // Arrange
            LobbyController controller = CreateController();
            controller.CreateLobby(CreatePlayer(1), CreateSettings(4, 150));

            // Act
            void PrepareLobby()
            {
                controller.PrepareLobbyForMatch(1);
            }

            // Assert
            Assert.That(
                PrepareLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.InsufficientPlayers));
        }

        [Test]
        public void PrepareLobbyForMatch_NonHost_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = CreateLobbyWithTwoPlayers(controller);

            // Act
            void PrepareLobby()
            {
                controller.PrepareLobbyForMatch(lobby.Participants[1].PlayerId);
            }

            // Assert
            Assert.That(PrepareLobby, Throws.TypeOf<UnauthorizedAccessException>());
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
        public void BeginExpulsion_NonHost_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);

            // Act
            void Begin()
            {
                manager.BeginExpulsion(2, lobby.LobbyId, 1);
            }

            // Assert
            Assert.That(Begin, Throws.TypeOf<UnauthorizedAccessException>());
        }

        [Test]
        public void BeginExpulsion_SelfExpulsion_ThrowsSelfExpulsionNotAllowed()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);

            // Act
            void Begin()
            {
                manager.BeginExpulsion(1, lobby.LobbyId, 1);
            }

            // Assert
            Assert.That(
                Begin,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.SelfExpulsionNotAllowed));
        }

        [Test]
        public void BeginExpulsion_PlayerAlreadyLeft_ThrowsPlayerNotInLobby()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.LeavePlayer(2);

            // Act
            void Begin()
            {
                manager.BeginExpulsion(1, lobby.LobbyId, 2);
            }

            // Assert
            Assert.That(
                Begin,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.PlayerNotInLobby));
        }

        [Test]
        public void CancelExpulsion_PendingExpulsion_RetainsMembershipAndAllowsStart()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.BeginExpulsion(1, lobby.LobbyId, 2);

            // Act
            manager.CancelExpulsion(lobby.LobbyId);
            Lobby startingLobby = manager.PrepareLobbyForMatch(1);

            // Assert
            Assert.That(
                new object[]
                {
                    startingLobby.Participants.Count,
                    startingLobby.KickedPlayers.Count
                },
                Is.EqualTo(new object[] { 2, 0 }));
        }

        [Test]
        public void BeginExpulsion_WhilePending_BlocksCompetingOperationsOnSameLobby()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.BeginExpulsion(1, lobby.LobbyId, 2);

            // Act
            void Prepare()
            {
                manager.PrepareLobbyForMatch(1);
            }

            // Assert
            Assert.That(
                Prepare,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.Unavailable));
        }

        [Test]
        public void BeginExpulsion_WhilePending_AllowsOperationsOnOtherLobbies()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.BeginExpulsion(1, lobby.LobbyId, 2);

            // Act
            Lobby otherLobby = manager.CreateLobby(CreatePlayer(4), CreateSettings(2, 100));

            // Assert
            Assert.That(otherLobby.State, Is.EqualTo(LobbyState.Waiting));
        }

        [Test]
        public void CompleteExpulsion_PendingExpulsion_RemovesPlayerAndFreesSeat()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.BeginExpulsion(1, lobby.LobbyId, 2);

            // Act
            Lobby updated = manager.CompleteExpulsion(1, lobby.LobbyId, 2);
            Lobby rejoined = manager.JoinPlayer(CreatePlayer(3), lobby.LobbyCode);

            // Assert
            Assert.That(
                new object[]
                {
                    updated.Participants.Count,
                    updated.KickedPlayers[0].PlayerId,
                    rejoined.Participants.Count
                },
                Is.EqualTo(new object[] { 1, 2, 2 }));
        }

        [Test]
        public void JoinPlayer_ExpelledPlayer_ThrowsPlayerExpelled()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            manager.BeginExpulsion(1, lobby.LobbyId, 2);
            manager.CompleteExpulsion(1, lobby.LobbyId, 2);

            // Act
            void Join()
            {
                manager.JoinPlayer(CreatePlayer(2), lobby.LobbyCode);
            }

            // Assert
            Assert.That(
                Join,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.PlayerExpelled));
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
            List<int> recipients = manager.GetChatRecipientIds(lobby.LobbyId, 3);

            // Assert
            Assert.That(recipients, Is.EquivalentTo(new List<int> { 1, 3 }));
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
            void Send()
            {
                manager.GetChatRecipientIds(lobby.LobbyId, 2);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [Test]
        public void CreateLobby_Guest_CannotBecomeHost()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Player guest = CreateGuest();

            // Act
            void Create()
            {
                manager.CreateLobby(guest, CreateSettings(2, 100));
            }

            // Assert
            Assert.That(Create, Throws.TypeOf<UnauthorizedAccessException>());
        }

        [Test]
        public void GetChatRecipientIds_MixedLobby_ExcludesGuests()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            manager.JoinPlayer(CreateGuest(), lobby.LobbyCode);

            // Act
            List<int> recipients = manager.GetChatRecipientIds(lobby.LobbyId, 1);

            // Assert
            Assert.That(recipients, Is.EqualTo(new List<int> { 1 }));
        }

        [Test]
        public void JoinPlayer_ExpelledGuest_CannotReturnToSameLobby()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = manager.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            Player guest = CreateGuest();
            manager.JoinPlayer(guest, lobby.LobbyCode);
            manager.BeginExpulsion(1, lobby.LobbyId, guest.PlayerId);
            manager.CompleteExpulsion(1, lobby.LobbyId, guest.PlayerId);

            // Act
            void Join()
            {
                manager.JoinPlayer(guest, lobby.LobbyCode);
            }

            // Assert
            Assert.That(
                Join,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(LobbyIssue.PlayerExpelled));
        }

        [TestCase(1, LobbyState.Closed)]
        [TestCase(2, LobbyState.Waiting)]
        public void CheckConnections_DeadlineReached_ReleasesSeat(int id, LobbyState state)
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = CreateLobbyWithTwoPlayers(new LobbyController(manager));
            DateTime now = DateTime.UtcNow;
            manager.TrackConnection(id, lobby.LobbyId, "session", now);
            manager.MarkDisconnected(id, "session", now);
            manager.CheckConnections(now.AddSeconds(1));

            // Act
            List<Lobby> changes = manager.CheckConnections(now.AddSeconds(45));
            bool renewed = manager.RenewConnection(
                id,
                lobby.LobbyId,
                "session",
                now.AddSeconds(45)).Retained;

            // Assert
            Assert.That(
                new object[] { changes.Count, changes[0].State, renewed },
                Is.EqualTo(new object[] { 1, state, false }));
        }

        [Test]
        public void RenewConnection_BeforeDeadline_RequiresOriginalSession()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            Lobby lobby = CreateLobbyWithTwoPlayers(new LobbyController(manager));
            DateTime now = DateTime.UtcNow;
            manager.TrackConnection(2, lobby.LobbyId, "session", now);
            manager.MarkDisconnected(2, "session", now);
            manager.CheckConnections(now.AddSeconds(1));

            // Act
            bool rejected = manager.RenewConnection(
                2,
                lobby.LobbyId,
                "other",
                now.AddSeconds(43)).Retained;
            (bool restored, Lobby snapshot) = manager.RenewConnection(
                2,
                lobby.LobbyId,
                "session",
                now.AddSeconds(44));
            List<Lobby> expired = manager.CheckConnections(now.AddSeconds(45));

            // Assert
            Assert.That(
                new object[] { rejected, restored, snapshot.Participants.Count, expired.Count },
                Is.EqualTo(new object[] { false, true, 2, 0 }));
        }

        [TestCase(false, LobbyIssue.Full)]
        [TestCase(true, LobbyIssue.AlreadyStarted)]
        public void JoinLobby_FullOrInProgress_ReturnsSpecificIssue(
            bool started,
            LobbyIssue expected)
        {
            // Arrange
            LobbyController controller = CreateController();
            Lobby lobby = controller.CreateLobby(CreatePlayer(1), CreateSettings(2, 100));
            controller.JoinLobby(CreatePlayer(2), lobby.LobbyCode);
            if (started)
            {
                controller.PrepareLobbyForMatch(1);
                controller.ConfirmMatchStarted(1);
            }

            // Act
            void Join()
            {
                controller.JoinLobby(CreatePlayer(3), lobby.LobbyCode);
            }

            // Assert
            Assert.That(
                Join,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue")
                    .EqualTo(expected));
        }

        [Test]
        public void FinishMatch_UnexpectedSaveFailure_ReleasesAllParticipants()
        {
            // Arrange
            LobbyManager manager = new LobbyManager();
            LobbyController controller = new LobbyController(manager);
            Lobby lobby = CreateLobbyWithTwoPlayers(controller);
            MatchEventPublisher publisher = new MatchEventPublisher(
                new MatchCallbackRegistry(),
                NullLogger<MatchEventPublisher>.Instance);
            publisher.MatchEnded += manager.ReleaseMatch;

            void ThrowSaveFailure()
            {
                throw new InvalidOperationException();
            }

            // Act
            publisher.FinishMatch(lobby.LobbyId, ThrowSaveFailure);

            // Assert
            Assert.That(CreateLobbyWithTwoPlayers(controller).Participants.Count, Is.EqualTo(2));
        }

        private static Player CreateGuest()
        {
            return new Player
            {
                PlayerId = -1,
                Username = "GUEST_1",
                IsGuest = true
            };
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