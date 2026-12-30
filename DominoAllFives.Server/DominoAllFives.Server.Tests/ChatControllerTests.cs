using System;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class ChatControllerTests
    {
        [TestCase(ChatScope.Lobby)]
        [TestCase(ChatScope.Match)]
        public void SendMessage_Guest_RejectsBeforeLookingUpRecipients(ChatScope scope)
        {
            // Arrange
            ChatController controller = new ChatController(new LobbyManager(), new MatchManager());
            Player guest = new Player { PlayerId = 1, Username = "GUEST", IsGuest = true };
            ChatMessage message = new ChatMessage { ContextId = 1, Scope = scope, Content = "Hola" };

            // Act
            TestDelegate send = () => controller.SendMessage(guest, message);

            // Assert
            Assert.That(send, Throws.TypeOf<UnauthorizedAccessException>());
        }

        [TestCase(0, ChatScope.Lobby)]
        [TestCase(-1, ChatScope.Match)]
        [TestCase(1, (ChatScope)999)]
        public void SendMessage_InvalidDestination_RejectsMessage(int contextId, ChatScope scope)
        {
            // Arrange
            ChatController controller = new ChatController(new LobbyManager(), new MatchManager());
            Player sender = new Player { PlayerId = 1, Username = "Player1" };
            ChatMessage message = new ChatMessage { ContextId = contextId, Scope = scope, Content = "Hola" };

            // Act
            TestDelegate send = () => controller.SendMessage(sender, message);

            // Assert
            Assert.That(send, Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property("ParamName").EqualTo("message"));
        }
    }
}
