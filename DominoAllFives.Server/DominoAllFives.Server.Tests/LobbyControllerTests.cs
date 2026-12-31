using System;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class LobbyControllerTests
    {
        [Test]
        public void Constructor_NullManager_ThrowsArgumentNullException()
        {
            // Arrange
            LobbyManager lobbyManager = null;

            void CreateController()
            {
                new LobbyController(lobbyManager);
            }

            // Act
            TestDelegate createController = CreateController;
            // Assert
            Assert.Throws<ArgumentNullException>(createController);
        }

        [TestCase(1)]
        [TestCase(5)]
        public void CreateLobby_InvalidPlayerLimit_ThrowsSpecificIssue(int maximumPlayers)
        {
            // Arrange
            LobbyController controller = CreateController();
            LobbySettings settings = CreateSettings(maximumPlayers, 100);

            void CreateLobby()
            {
                controller.CreateLobby(CreatePlayer(1), settings);
            }

            // Act
            TestDelegate createLobby = CreateLobby;
            // Assert
            Assert.That(
                createLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue").EqualTo(LobbyIssue.InvalidPlayerLimit));
        }

        [Test]
        public void CreateLobby_InvalidTargetPoints_ThrowsSpecificIssue()
        {
            // Arrange
            LobbyController controller = CreateController();
            LobbySettings settings = CreateSettings(4, 300);

            void CreateLobby()
            {
                controller.CreateLobby(CreatePlayer(1), settings);
            }

            // Act
            TestDelegate createLobby = CreateLobby;
            // Assert
            Assert.That(
                createLobby,
                Throws.TypeOf<LobbyRuleException>()
                    .With.Property("Issue").EqualTo(LobbyIssue.InvalidTargetPoints));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void JoinLobby_InvalidCode_ThrowsArgumentException(string lobbyCode)
        {
            // Arrange
            LobbyController controller = CreateController();

            void JoinLobby()
            {
                controller.JoinLobby(CreatePlayer(1), lobbyCode);
            }

            // Act
            TestDelegate joinLobby = JoinLobby;
            // Assert
            Assert.That(joinLobby, Throws.InstanceOf<ArgumentException>());
        }

        [TestCase(0)]
        public void LeaveLobby_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int playerId)
        {
            // Arrange
            LobbyController controller = CreateController();

            void LeaveLobby()
            {
                controller.LeaveLobby(playerId);
            }

            // Act
            TestDelegate leaveLobby = LeaveLobby;
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(leaveLobby);
        }

        [Test]
        public void CreateLobby_BlankUsername_ThrowsArgumentException()
        {
            // Arrange
            LobbyController controller = CreateController();
            Player player = CreatePlayer(1);
            player.Username = "   ";

            void CreateLobby()
            {
                controller.CreateLobby(
                    player,
                    CreateSettings(4, 100));
            }

            // Act
            TestDelegate createLobby = CreateLobby;
            // Assert
            Assert.Throws<ArgumentException>(createLobby);
        }

        [Test]
        public void LeaveLobby_UnknownGuest_ReturnsPlayerNotInLobby()
        {
            // Arrange
            LobbyController controller = CreateController();

            void LeaveLobby()
            {
                controller.LeaveLobby(-1);
            }

            // Act
            TestDelegate leave = LeaveLobby;

            // Assert
            Assert.That(leave, Throws.TypeOf<LobbyRuleException>()
                .With.Property("Issue").EqualTo(LobbyIssue.PlayerNotInLobby));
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
