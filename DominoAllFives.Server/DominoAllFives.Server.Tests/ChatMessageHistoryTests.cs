using System;
using System.Collections.Generic;

using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class ChatMessageHistoryTests
    {
        private const int LobbyContextId = 10;

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_NonPositiveCapacity_ThrowsArgumentOutOfRangeException(int capacity)
        {
            // Arrange
            // Capacity provided by TestCase.

            // Act
            void CreateHistory()
            {
                ChatMessageHistory unused = new ChatMessageHistory(capacity);
            }

            // Assert
            Assert.That(
                CreateHistory,
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property("ParamName")
                    .EqualTo("capacity"));
        }

        [Test]
        public void AddMessage_NullMessage_ThrowsArgumentNullException()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();

            // Act
            void Add()
            {
                history.AddMessage(null);
            }

            // Assert
            Assert.That(Add, Throws.TypeOf<ArgumentNullException>());
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void AddMessage_NonPositiveContextId_ThrowsArgumentOutOfRangeException(int contextId)
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            ChatMessage message = CreateMessage(ChatScope.Lobby, contextId, "Hola");

            // Act
            void Add()
            {
                history.AddMessage(message);
            }

            // Assert
            Assert.That(
                Add,
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property("ParamName")
                    .EqualTo("message"));
        }

        [Test]
        public void AddMessage_SequentialMessagesInSameContext_AssignsIncrementingSequenceNumbers()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            ChatMessage first = CreateMessage(ChatScope.Lobby, LobbyContextId, "Primero");
            ChatMessage second = CreateMessage(ChatScope.Lobby, LobbyContextId, "Segundo");

            // Act
            int firstSequence = history.AddMessage(first);
            int secondSequence = history.AddMessage(second);

            // Assert
            Assert.That(
                new List<int> { firstSequence, secondSequence, second.SequenceNumber },
                Is.EqualTo(new List<int> { 1, 2, 2 }));
        }

        [Test]
        public void GetMessagesAfter_ZeroCursor_ReturnsAllMessagesInOrder()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Uno"));
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Dos"));

            // Act
            List<ChatMessage> missed = history.GetMessagesAfter(
                ChatScope.Lobby,
                LobbyContextId,
                0);

            // Assert
            Assert.That(ExtractContents(missed), Is.EqualTo(new List<string> { "Uno", "Dos" }));
        }

        [Test]
        public void GetMessagesAfter_ExistingSequenceCursor_ReturnsOnlyNewerMessages()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Uno"));
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Dos"));
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Tres"));

            // Act
            List<ChatMessage> missed = history.GetMessagesAfter(
                ChatScope.Lobby,
                LobbyContextId,
                1);

            // Assert
            Assert.That(ExtractContents(missed), Is.EqualTo(new List<string> { "Dos", "Tres" }));
        }

        [Test]
        public void GetMessagesAfter_UpToDateCursor_ReturnsEmptyList()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Uno"));
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Dos"));

            // Act
            List<ChatMessage> missed = history.GetMessagesAfter(
                ChatScope.Lobby,
                LobbyContextId,
                2);

            // Assert
            Assert.That(missed, Is.Empty);
        }

        [Test]
        public void GetMessagesAfter_ExceedingCapacity_EvictsOldestMessagesAndPreservesOrder()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory(3);
            for (int index = 1; index <= 5; index++)
            {
                history.AddMessage(
                    CreateMessage(ChatScope.Lobby, LobbyContextId, "Mensaje " + index));
            }

            // Act
            List<ChatMessage> missed = history.GetMessagesAfter(
                ChatScope.Lobby,
                LobbyContextId,
                0);

            // Assert
            Assert.That(
                ExtractContents(missed),
                Is.EqualTo(new List<string> { "Mensaje 3", "Mensaje 4", "Mensaje 5" }));
        }

        [Test]
        public void GetMessagesAfter_SameIdAcrossLobbyAndMatch_IsolatesContexts()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "En lobby"));
            history.AddMessage(CreateMessage(ChatScope.Match, LobbyContextId, "En partida"));

            // Act
            List<ChatMessage> missed = history.GetMessagesAfter(
                ChatScope.Match,
                LobbyContextId,
                0);

            // Assert
            Assert.That(ExtractContents(missed), Is.EqualTo(new List<string> { "En partida" }));
        }

        [Test]
        public void GetMessagesAfter_MutatingSourceAndReturnedCopy_PreservesStoredSnapshot()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            ChatMessage source = CreateMessage(ChatScope.Lobby, LobbyContextId, "Original");
            history.AddMessage(source);
            source.Content = "Alterado";
            List<ChatMessage> firstRead = history.GetMessagesAfter(
                ChatScope.Lobby,
                LobbyContextId,
                0);
            firstRead[0].Content = "Alterado en copia";

            // Act
            List<ChatMessage> secondRead = history.GetMessagesAfter(
                ChatScope.Lobby,
                LobbyContextId,
                0);

            // Assert
            Assert.That(secondRead[0].Content, Is.EqualTo("Original"));
        }

        [Test]
        public void ClearContext_ExistingContext_RemovesStoredMessages()
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();
            history.AddMessage(CreateMessage(ChatScope.Lobby, LobbyContextId, "Mensaje"));

            // Act
            history.ClearContext(ChatScope.Lobby, LobbyContextId);

            // Assert
            Assert.That(
                history.GetMessagesAfter(ChatScope.Lobby, LobbyContextId, 0),
                Is.Empty);
        }

        [TestCase(0, 0, "contextId")]
        [TestCase(-1, 0, "contextId")]
        [TestCase(1, -1, "lastSequenceNumber")]
        public void GetMessagesAfter_InvalidArguments_ThrowsArgumentOutOfRangeException(
            int contextId,
            int lastSequenceNumber,
            string expectedParamName)
        {
            // Arrange
            ChatMessageHistory history = new ChatMessageHistory();

            // Act
            void Read()
            {
                history.GetMessagesAfter(ChatScope.Lobby, contextId, lastSequenceNumber);
            }

            // Assert
            Assert.That(
                Read,
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property("ParamName")
                    .EqualTo(expectedParamName));
        }

        private static ChatMessage CreateMessage(ChatScope scope, int contextId, string content)
        {
            return new ChatMessage
            {
                Scope = scope,
                ContextId = contextId,
                SenderId = 1,
                SenderUsername = "Ana",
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