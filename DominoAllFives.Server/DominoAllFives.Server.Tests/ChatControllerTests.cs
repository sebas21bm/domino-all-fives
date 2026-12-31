using System;
using System.Collections.Generic;

using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class ChatControllerTests
    {
        private const int MaximumMessageLength = 150;

        [Test]
        public void SendMessage_ValidLobbyMessage_ReturnsOnlyRegisteredLobbyRecipients()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            lobbyManager.JoinPlayer(CreateRegisteredPlayer(2, "Member"), lobby.LobbyCode);
            lobbyManager.JoinPlayer(CreateGuestPlayer(-1, "GUEST_1"), lobby.LobbyCode);
            lobbyManager.CreateLobby(CreateRegisteredPlayer(3, "Other"), CreateLobbySettings());
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Hola");

            // Act
            List<int> recipientIds = controller.SendMessage(host, message);

            // Assert
            Assert.That(recipientIds, Is.EquivalentTo(new List<int> { 1, 2 }));
        }

        [Test]
        public void SendMessage_ValidMatchMessage_ReturnsOnlyRegisteredMatchRecipients()
        {
            // Arrange
            MatchManager matchManager = new MatchManager();
            ChatController controller = new ChatController(new LobbyManager(), matchManager);
            Player sender = CreateRegisteredPlayer(1, "Ana");
            matchManager.CreateMatch(10, new List<int> { 1, 2, -1 }, 100);
            matchManager.CreateMatch(20, new List<int> { 3, 4 }, 100);
            ChatMessage message = CreateMessage(ChatScope.Match, 10, "Turno listo");

            // Act
            List<int> recipientIds = controller.SendMessage(sender, message);

            // Assert
            Assert.That(recipientIds, Is.EquivalentTo(new List<int> { 1, 2 }));
        }

        [Test]
        public void SendMessage_MessageWithSurroundingSpaces_TrimsContent()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage message = CreateMessage(
                ChatScope.Lobby,
                lobby.LobbyId,
                "  Buena jugada  ");

            // Act
            controller.SendMessage(host, message);

            // Assert
            Assert.That(message.Content, Is.EqualTo("Buena jugada"));
        }

        [Test]
        public void SendMessage_SpoofedSenderId_AssignsAuthenticatedSenderId()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Hola");
            message.SenderId = 999;

            // Act
            controller.SendMessage(host, message);

            // Assert
            Assert.That(message.SenderId, Is.EqualTo(1));
        }

        [Test]
        public void SendMessage_SpoofedSenderUsername_AssignsAuthenticatedUsername()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Hola");
            message.SenderUsername = "Impostor";

            // Act
            controller.SendMessage(host, message);

            // Assert
            Assert.That(message.SenderUsername, Is.EqualTo("Host"));
        }

        [Test]
        public void SendMessage_SenderNotInLobby_ThrowsPlayerNotInChat()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Player outsider = CreateRegisteredPlayer(2, "Outsider");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Hola");

            // Act
            void Send()
            {
                controller.SendMessage(outsider, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [Test]
        public void SendMessage_SenderNotInMatch_ThrowsPlayerNotInChat()
        {
            // Arrange
            MatchManager matchManager = new MatchManager();
            ChatController controller = new ChatController(new LobbyManager(), matchManager);
            Player outsider = CreateRegisteredPlayer(3, "Outsider");
            matchManager.CreateMatch(10, new List<int> { 1, 2 }, 100);
            ChatMessage message = CreateMessage(ChatScope.Match, 10, "Hola");

            // Act
            void Send()
            {
                controller.SendMessage(outsider, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [Test]
        public void SendMessage_LobbyAlreadyStarted_ThrowsPlayerNotInChat()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            lobbyManager.JoinPlayer(CreateRegisteredPlayer(2, "Member"), lobby.LobbyCode);
            lobbyManager.PrepareLobbyForMatch(host.PlayerId);
            lobbyManager.ConfirmMatchStarted(host.PlayerId);
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Hola");

            // Act
            void Send()
            {
                controller.SendMessage(host, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [Test]
        public void SendMessage_MatchAlreadyFinished_ThrowsPlayerNotInChat()
        {
            // Arrange
            MatchManager matchManager = new MatchManager();
            ChatController controller = new ChatController(new LobbyManager(), matchManager);
            Player sender = CreateRegisteredPlayer(1, "Ana");
            matchManager.CreateMatch(10, new List<int> { 1, 2 }, 100);
            matchManager.LeaveMatch(10, 2);
            ChatMessage message = CreateMessage(ChatScope.Match, 10, "Hola");

            // Act
            void Send()
            {
                controller.SendMessage(sender, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   \t  ")]
        public void SendMessage_EmptyOrWhitespaceContent_ThrowsEmptyMessage(string content)
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, content);

            // Act
            void Send()
            {
                controller.SendMessage(host, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.EmptyMessage));
        }

        [Test]
        public void SendMessage_ExactMaximumLengthAfterTrim_KeepsNormalizedContent()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            string exactContent = new string('a', MaximumMessageLength);
            ChatMessage message = CreateMessage(
                ChatScope.Lobby,
                lobby.LobbyId,
                "  " + exactContent + "  ");

            // Act
            controller.SendMessage(host, message);

            // Assert
            Assert.That(message.Content, Is.EqualTo(exactContent));
        }

        [Test]
        public void SendMessage_ContentExceedingMaximumLength_ThrowsMessageTooLong()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            string oversizedContent = new string('a', MaximumMessageLength + 1);
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, oversizedContent);

            // Act
            void Send()
            {
                controller.SendMessage(host, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.MessageTooLong));
        }

        [TestCase("Eres un idiota")]
        [TestCase("You are a moron")]
        [TestCase("Que babaca")]
        [TestCase("Qué estúpido")]
        [TestCase("No seas iiiidiiiiooootaaa")]
        [TestCase("Eres i d i o t a")]
        public void SendMessage_BlockedWordOrEvasion_ThrowsContentNotAllowed(string content)
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage message = CreateMessage(ChatScope.Lobby, lobby.LobbyId, content);

            // Act
            void Send()
            {
                controller.SendMessage(host, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.ContentNotAllowed));
        }

        [TestCase(ChatScope.Lobby)]
        [TestCase(ChatScope.Match)]
        public void SendMessage_Guest_ThrowsUnauthorizedAccessException(ChatScope scope)
        {
            // Arrange
            ChatController controller = new ChatController(new LobbyManager(), new MatchManager());
            Player guest = CreateGuestPlayer(1, "GUEST");
            ChatMessage message = CreateMessage(scope, 1, "Hola");

            // Act
            void Send()
            {
                controller.SendMessage(guest, message);
            }

            // Assert
            Assert.That(Send, Throws.TypeOf<UnauthorizedAccessException>());
        }

        [TestCase(0, ChatScope.Lobby)]
        [TestCase(-1, ChatScope.Match)]
        [TestCase(1, (ChatScope)999)]
        public void SendMessage_InvalidDestination_ThrowsArgumentOutOfRangeException(
            int contextId,
            ChatScope scope)
        {
            // Arrange
            ChatController controller = new ChatController(new LobbyManager(), new MatchManager());
            Player sender = CreateRegisteredPlayer(1, "Player1");
            ChatMessage message = CreateMessage(scope, contextId, "Hola");

            // Act
            void Send()
            {
                controller.SendMessage(sender, message);
            }

            // Assert
            Assert.That(
                Send,
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property("ParamName")
                    .EqualTo("message"));
        }

        [Test]
        public void SendMessage_ValidLobbyMessages_AssignsIncrementingSequenceNumbers()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            ChatMessage first = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Uno");
            ChatMessage second = CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Dos");

            // Act
            controller.SendMessage(host, first);
            controller.SendMessage(host, second);

            // Assert
            Assert.That(
                new List<int> { first.SequenceNumber, second.SequenceNumber },
                Is.EqualTo(new List<int> { 1, 2 }));
        }

        [Test]
        public void GetMissedMessages_ValidLobbyParticipant_ReturnsMessagesAfterCursor()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Player member = CreateRegisteredPlayer(2, "Member");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            lobbyManager.JoinPlayer(member, lobby.LobbyCode);
            controller.SendMessage(host, CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Primero"));
            controller.SendMessage(host, CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Segundo"));
            controller.SendMessage(host, CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Tercero"));

            // Act
            List<ChatMessage> missed = controller.GetMissedMessages(
                member,
                ChatScope.Lobby,
                lobby.LobbyId,
                1);

            // Assert
            Assert.That(
                ExtractContents(missed),
                Is.EqualTo(new List<string> { "Segundo", "Tercero" }));
        }

        [Test]
        public void GetMissedMessages_ValidMatchParticipant_ReturnsMessagesAfterCursor()
        {
            // Arrange
            MatchManager matchManager = new MatchManager();
            ChatController controller = new ChatController(new LobbyManager(), matchManager);
            Player firstPlayer = CreateRegisteredPlayer(1, "Ana");
            Player secondPlayer = CreateRegisteredPlayer(2, "Luis");
            matchManager.CreateMatch(10, new List<int> { 1, 2 }, 100);
            controller.SendMessage(firstPlayer, CreateMessage(ChatScope.Match, 10, "Inicio"));
            controller.SendMessage(firstPlayer, CreateMessage(ChatScope.Match, 10, "Jugada"));

            // Act
            List<ChatMessage> missed = controller.GetMissedMessages(
                secondPlayer,
                ChatScope.Match,
                10,
                1);

            // Assert
            Assert.That(ExtractContents(missed), Is.EqualTo(new List<string> { "Jugada" }));
        }

        [Test]
        public void GetMissedMessages_PlayerNotInLobby_ThrowsPlayerNotInChat()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Player outsider = CreateRegisteredPlayer(2, "Outsider");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());

            // Act
            void Read()
            {
                controller.GetMissedMessages(outsider, ChatScope.Lobby, lobby.LobbyId, 0);
            }

            // Assert
            Assert.That(
                Read,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [Test]
        public void GetMissedMessages_PlayerNotInMatch_ThrowsPlayerNotInChat()
        {
            // Arrange
            MatchManager matchManager = new MatchManager();
            ChatController controller = new ChatController(new LobbyManager(), matchManager);
            Player outsider = CreateRegisteredPlayer(3, "Outsider");
            matchManager.CreateMatch(10, new List<int> { 1, 2 }, 100);

            // Act
            void Read()
            {
                controller.GetMissedMessages(outsider, ChatScope.Match, 10, 0);
            }

            // Assert
            Assert.That(
                Read,
                Throws.TypeOf<ChatRuleException>()
                    .With.Property("Issue")
                    .EqualTo(ChatIssue.PlayerNotInChat));
        }

        [TestCase(ChatScope.Lobby)]
        [TestCase(ChatScope.Match)]
        public void GetMissedMessages_Guest_ThrowsUnauthorizedAccessException(ChatScope scope)
        {
            // Arrange
            ChatController controller = new ChatController(new LobbyManager(), new MatchManager());
            Player guest = CreateGuestPlayer(1, "GUEST");

            // Act
            void Read()
            {
                controller.GetMissedMessages(guest, scope, 1, 0);
            }

            // Assert
            Assert.That(Read, Throws.TypeOf<UnauthorizedAccessException>());
        }

        [TestCase(0, ChatScope.Lobby, 0, "contextId")]
        [TestCase(1, ChatScope.Lobby, -1, "lastSequenceNumber")]
        [TestCase(1, (ChatScope)999, 0, "scope")]
        public void GetMissedMessages_InvalidArguments_ThrowsArgumentOutOfRangeException(
            int contextId,
            ChatScope scope,
            int lastSequenceNumber,
            string expectedParamName)
        {
            // Arrange
            ChatController controller = new ChatController(new LobbyManager(), new MatchManager());
            Player player = CreateRegisteredPlayer(1, "Player1");

            // Act
            void Read()
            {
                controller.GetMissedMessages(player, scope, contextId, lastSequenceNumber);
            }

            // Assert
            Assert.That(
                Read,
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property("ParamName")
                    .EqualTo(expectedParamName));
        }

        [Test]
        public void ClearContext_ExistingLobbyHistory_RemovesStoredMessages()
        {
            // Arrange
            LobbyManager lobbyManager = new LobbyManager();
            ChatController controller = new ChatController(lobbyManager, new MatchManager());
            Player host = CreateRegisteredPlayer(1, "Host");
            Lobby lobby = lobbyManager.CreateLobby(host, CreateLobbySettings());
            controller.SendMessage(host, CreateMessage(ChatScope.Lobby, lobby.LobbyId, "Hola"));

            // Act
            controller.ClearContext(ChatScope.Lobby, lobby.LobbyId);

            // Assert
            Assert.That(
                controller.GetMissedMessages(host, ChatScope.Lobby, lobby.LobbyId, 0),
                Is.Empty);
        }

        private static Player CreateRegisteredPlayer(int playerId, string username)
        {
            return new Player
            {
                PlayerId = playerId,
                Username = username,
                IsGuest = false
            };
        }

        private static Player CreateGuestPlayer(int playerId, string username)
        {
            return new Player
            {
                PlayerId = playerId,
                Username = username,
                IsGuest = true
            };
        }

        private static LobbySettings CreateLobbySettings()
        {
            return new LobbySettings
            {
                MaxPlayers = 4,
                TargetPoints = 100
            };
        }

        private static ChatMessage CreateMessage(ChatScope scope, int contextId, string content)
        {
            return new ChatMessage
            {
                Scope = scope,
                ContextId = contextId,
                Content = content
            };
        }

        private static List<string> ExtractContents(List<ChatMessage> messages)
        {
            List<string> contents = new List<string>();
            foreach (ChatMessage message in messages)
            {
                contents.Add(message.Content);
            }

            return contents;
        }
    }
}