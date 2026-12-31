using System;
using System.Collections.Generic;
using System.ServiceModel;

using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Infrastructure.Chat;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class ChatEventPublisherTests
    {
        private const int FirstPlayerId = 9101;
        private const int SecondPlayerId = 9102;

        private ChatCallbackRegistry _registry;
        private FakeLogger _logger;
        private ChatEventPublisher _publisher;
        private List<string> _activeSessions;

        [SetUp]
        public void SetUp()
        {
            _registry = new ChatCallbackRegistry();
            _logger = new FakeLogger();
            _publisher = new ChatEventPublisher(_registry, _logger);
            _activeSessions = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            SessionManager.SessionEnded -= _registry.RemoveSession;
            foreach (string sessionKey in _activeSessions)
            {
                SessionManager.RemoveSession(sessionKey);
            }

            _activeSessions.Clear();
        }

        [Test]
        public void RemoveCallback_PreviousRegistration_KeepsReplacement()
        {
            // Arrange
            string key = SessionManager.CreateSession(FirstPlayerId);
            _activeSessions.Add(key);
            SessionCallbackRegistration<IChatCallback> previous =
                new SessionCallbackRegistration<IChatCallback>(new FakeChatCallback(), key);
            SessionCallbackRegistration<IChatCallback> replacement =
                new SessionCallbackRegistration<IChatCallback>(new FakeChatCallback(), key);
            _registry.RegisterCallback(FirstPlayerId, previous);
            _registry.RegisterCallback(FirstPlayerId, replacement);

            // Act
            _registry.RemoveCallback(FirstPlayerId, previous);
            _registry.TryGetRegistration(
                FirstPlayerId, out SessionCallbackRegistration<IChatCallback> current);

            // Assert
            Assert.That(current, Is.SameAs(replacement));
        }

        [Test]
        public void PublishMessageReceived_ActiveRecipients_DeliversToAllCallbacks()
        {
            // Arrange
            FakeChatCallback firstCallback = new FakeChatCallback();
            FakeChatCallback secondCallback = new FakeChatCallback();
            RegisterCallback(FirstPlayerId, firstCallback);
            RegisterCallback(SecondPlayerId, secondCallback);
            ChatMessage message = CreateMessage("Buena partida");

            // Act
            _publisher.PublishMessageReceived(
                new List<int> { FirstPlayerId, SecondPlayerId },
                message);

            // Assert
            List<int> deliveredCounts = new List<int>
            {
                firstCallback.ReceivedCount,
                secondCallback.ReceivedCount
            };
            Assert.That(deliveredCounts, Is.EqualTo(new List<int> { 1, 1 }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PublishMessageReceived_OneCallbackFails_DeliversToRemainingRecipients(
            bool throwCommunicationException)
        {
            // Arrange
            Exception failure = new TimeoutException("Callback timed out.");
            if (throwCommunicationException)
            {
                failure = new CommunicationException("Channel faulted.");
            }

            FakeChatCallback failingCallback = new FakeChatCallback(failure);
            FakeChatCallback healthyCallback = new FakeChatCallback();
            RegisterCallback(FirstPlayerId, failingCallback);
            RegisterCallback(SecondPlayerId, healthyCallback);
            ChatMessage message = CreateMessage("Sigue el turno");

            // Act
            _publisher.PublishMessageReceived(
                new List<int> { FirstPlayerId, SecondPlayerId },
                message);

            // Assert
            Assert.That(healthyCallback.ReceivedCount, Is.EqualTo(1));
        }

        [Test]
        public void PublishMessageReceived_OneCallbackFails_RemovesFailedCallbackFromRegistry()
        {
            // Arrange
            FakeChatCallback failingCallback = new FakeChatCallback(
                new CommunicationException("Channel faulted."));
            RegisterCallback(FirstPlayerId, failingCallback);
            ChatMessage message = CreateMessage("Hola");

            // Act
            _publisher.PublishMessageReceived(new List<int> { FirstPlayerId }, message);

            // Assert
            bool isRegistered = _registry.TryGetRegistration(
                FirstPlayerId,
                out SessionCallbackRegistration<IChatCallback> _);
            Assert.That(isRegistered, Is.False);
        }

        [Test]
        public void PublishMessageReceived_OneCallbackFails_LogsDebugLevel()
        {
            // Arrange
            FakeChatCallback failingCallback = new FakeChatCallback(
                new CommunicationException("Channel faulted."));
            RegisterCallback(FirstPlayerId, failingCallback);
            ChatMessage message = CreateMessage("Hola");

            // Act
            _publisher.PublishMessageReceived(new List<int> { FirstPlayerId }, message);

            // Assert
            Assert.That(_logger.LastLevel, Is.EqualTo(LogLevel.Debug));
        }

        [Test]
        public void PublishMessageReceived_OneCallbackFails_DoesNotLogMessageContent()
        {
            // Arrange
            const string sensitiveContent = "Mensaje privado de prueba";
            FakeChatCallback failingCallback = new FakeChatCallback(
                new CommunicationException("Channel faulted."));
            RegisterCallback(FirstPlayerId, failingCallback);
            ChatMessage message = CreateMessage(sensitiveContent);

            // Act
            _publisher.PublishMessageReceived(new List<int> { FirstPlayerId }, message);

            // Assert
            Assert.That(_logger.LastMessage, Does.Not.Contain(sensitiveContent));
        }

        [Test]
        public void PublishMessageReceived_SessionRemoved_DoesNotDeliverToEndedSession()
        {
            // Arrange
            SessionManager.SessionEnded += _registry.RemoveSession;
            FakeChatCallback endedCallback = new FakeChatCallback();
            string endedSession = RegisterCallback(FirstPlayerId, endedCallback);
            SessionManager.RemoveSession(endedSession);
            ChatMessage message = CreateMessage("Hola");

            // Act
            _publisher.PublishMessageReceived(new List<int> { FirstPlayerId }, message);

            // Assert
            Assert.That(endedCallback.ReceivedCount, Is.EqualTo(0));
        }

        private static ChatMessage CreateMessage(string content)
        {
            return new ChatMessage
            {
                Scope = ChatScope.Lobby,
                ContextId = 1,
                SenderId = FirstPlayerId,
                SenderUsername = "Ana",
                Content = content
            };
        }

        private string RegisterCallback(int playerId, IChatCallback callback)
        {
            string sessionKey = SessionManager.CreateSession(playerId);
            _activeSessions.Add(sessionKey);
            _registry.RegisterCallback(
                playerId,
                new SessionCallbackRegistration<IChatCallback>(callback, sessionKey));
            return sessionKey;
        }

        private sealed class FakeChatCallback : IChatCallback
        {
            private readonly Exception _failureToThrow;

            public int ReceivedCount { get; private set; }

            public FakeChatCallback(Exception failureToThrow = null)
            {
                _failureToThrow = failureToThrow;
            }

            public void OnMessageReceived(ChatMessage message)
            {
                if (_failureToThrow != null)
                {
                    throw _failureToThrow;
                }

                ReceivedCount++;
            }
        }

        private sealed class FakeLogger : ILogger<ChatEventPublisher>
        {
            public LogLevel? LastLevel { get; private set; }
            public string LastMessage { get; private set; } = string.Empty;

            public IDisposable BeginScope<TState>(TState state)
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception exception,
                Func<TState, Exception, string> formatter)
            {
                LastLevel = logLevel;
                LastMessage = formatter != null
                    ? formatter(state, exception)
                    : string.Empty;
            }
        }
    }
}