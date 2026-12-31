using System;
using System.Collections.Generic;
using System.ServiceModel;

using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Infrastructure.Lobby;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class LobbyEventPublisherTests
    {
        private const int HostPlayerId = 9201;
        private const int ExpelledPlayerId = 9202;

        private LobbyCallbackRegistry _registry;
        private FakeLogger _logger;
        private LobbyEventPublisher _publisher;
        private List<string> _activeSessions;

        [SetUp]
        public void SetUp()
        {
            _registry = new LobbyCallbackRegistry();
            _logger = new FakeLogger();
            _publisher = new LobbyEventPublisher(_registry, _logger);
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
            string key = SessionManager.CreateSession(HostPlayerId);
            _activeSessions.Add(key);
            SessionCallbackRegistration<ILobbyCallback> previous =
                new SessionCallbackRegistration<ILobbyCallback>(new FakeLobbyCallback(), key);
            SessionCallbackRegistration<ILobbyCallback> replacement =
                new SessionCallbackRegistration<ILobbyCallback>(new FakeLobbyCallback(), key);
            _registry.RegisterCallback(HostPlayerId, previous);
            _registry.RegisterCallback(HostPlayerId, replacement);

            // Act
            _registry.RemoveCallback(HostPlayerId, previous);
            _registry.TryGetRegistration(
                HostPlayerId, out SessionCallbackRegistration<ILobbyCallback> current);

            // Assert
            Assert.That(current, Is.SameAs(replacement));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PublishPlayerExpelled_ActiveRegistration_NotifiesExpulsionStatus(bool banned)
        {
            // Arrange
            FakeLobbyCallback callback = new FakeLobbyCallback();
            SessionCallbackRegistration<ILobbyCallback> registration =
                RegisterCallback(ExpelledPlayerId, callback);

            // Act
            _publisher.PublishPlayerExpelled(ExpelledPlayerId, registration, banned);

            // Assert
            Assert.That(
                new object[] { callback.ExpelledCount, callback.LastBannedFlag },
                Is.EqualTo(new object[] { 1, banned }));
        }

        [Test]
        public void PublishPlayerExpelled_ActiveRegistration_RemovesCallbackFromRegistry()
        {
            // Arrange
            FakeLobbyCallback callback = new FakeLobbyCallback();
            SessionCallbackRegistration<ILobbyCallback> registration =
                RegisterCallback(ExpelledPlayerId, callback);

            // Act
            _publisher.PublishPlayerExpelled(ExpelledPlayerId, registration, false);

            // Assert
            bool isRegistered = _registry.TryGetRegistration(
                ExpelledPlayerId,
                out SessionCallbackRegistration<ILobbyCallback> _);
            Assert.That(isRegistered, Is.False);
        }

        [Test]
        public void PublishPlayerExpelled_NullRegistration_DoesNotLogFailure()
        {
            // Arrange

            // Act
            _publisher.PublishPlayerExpelled(ExpelledPlayerId, null, false);

            // Assert
            Assert.That(_logger.LastLevel, Is.Null);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PublishPlayerExpelled_CallbackFails_LogsDebugAndRemovesCallback(
            bool throwCommunicationException)
        {
            // Arrange
            Exception failure = new TimeoutException("Callback timed out.");
            if (throwCommunicationException)
            {
                failure = new CommunicationException("Channel faulted.");
            }

            FakeLobbyCallback failingCallback = new FakeLobbyCallback(failure);
            SessionCallbackRegistration<ILobbyCallback> registration =
                RegisterCallback(ExpelledPlayerId, failingCallback);

            // Act
            _publisher.PublishPlayerExpelled(ExpelledPlayerId, registration, true);

            // Assert
            bool isRegistered = _registry.TryGetRegistration(
                ExpelledPlayerId,
                out SessionCallbackRegistration<ILobbyCallback> _);
            Assert.That(
                new object[] { _logger.LastLevel, isRegistered },
                Is.EqualTo(new object[] { LogLevel.Debug, false }));
        }

        [Test]
        public void PublishPlayerExpelled_DisposedCallbackChannel_LogsDebugAndRemovesCallback()
        {
            // Arrange
            FakeLobbyCallback failingCallback = new FakeLobbyCallback(
                new ObjectDisposedException("channel"));
            SessionCallbackRegistration<ILobbyCallback> registration =
                RegisterCallback(ExpelledPlayerId, failingCallback);

            // Act
            _publisher.PublishPlayerExpelled(ExpelledPlayerId, registration, false);

            // Assert
            bool isRegistered = _registry.TryGetRegistration(
                ExpelledPlayerId,
                out SessionCallbackRegistration<ILobbyCallback> _);
            Assert.That(
                new object[] { _logger.LastLevel, isRegistered },
                Is.EqualTo(new object[] { LogLevel.Debug, false }));
        }

        [Test]
        public void PublishLobbyChanged_AfterExpulsion_NotifiesRemainingParticipantsOnly()
        {
            // Arrange
            FakeLobbyCallback hostCallback = new FakeLobbyCallback();
            FakeLobbyCallback expelledCallback = new FakeLobbyCallback();
            RegisterCallback(HostPlayerId, hostCallback);
            SessionCallbackRegistration<ILobbyCallback> expelledRegistration =
                RegisterCallback(ExpelledPlayerId, expelledCallback);
            _publisher.PublishPlayerExpelled(ExpelledPlayerId, expelledRegistration, false);
            Lobby updatedLobby = new Lobby
            {
                LobbyId = 1,
                LobbyCode = "ABC123",
                Participants = new List<Player>
                {
                    new Player
                    {
                        PlayerId = HostPlayerId,
                        Username = "Host"
                    }
                }
            };

            // Act
            _publisher.PublishLobbyChanged(updatedLobby);

            // Assert
            Assert.That(
                new List<int>
                {
                    hostCallback.LobbyChangedCount,
                    expelledCallback.LobbyChangedCount
                },
                Is.EqualTo(new List<int> { 1, 0 }));
        }

        private SessionCallbackRegistration<ILobbyCallback> RegisterCallback(
            int playerId,
            ILobbyCallback callback)
        {
            string sessionKey = SessionManager.CreateSession(playerId);
            _activeSessions.Add(sessionKey);
            SessionCallbackRegistration<ILobbyCallback> registration =
                new SessionCallbackRegistration<ILobbyCallback>(callback, sessionKey);
            _registry.RegisterCallback(playerId, registration);
            return registration;
        }

        private sealed class FakeLobbyCallback : ILobbyCallback
        {
            private readonly Exception _expulsionFailure;

            public int LobbyChangedCount { get; private set; }
            public int ExpelledCount { get; private set; }
            public bool? LastBannedFlag { get; private set; }

            public FakeLobbyCallback(Exception expulsionFailure = null)
            {
                _expulsionFailure = expulsionFailure;
            }

            public void OnLobbyChanged(Lobby lobby)
            {
                LobbyChangedCount++;
            }

            public void OnLobbyClosed()
            {
            }

            public void OnPlayerExpelled(bool isBanned)
            {
                if (_expulsionFailure != null)
                {
                    throw _expulsionFailure;
                }

                ExpelledCount++;
                LastBannedFlag = isBanned;
            }

            public void OnMatchStarted(int matchId)
            {
            }
        }

        private sealed class FakeLogger : ILogger<LobbyEventPublisher>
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
                if (formatter != null)
                {
                    LastMessage = formatter(state, exception);
                }
                else
                {
                    LastMessage = string.Empty;
                }
            }
        }
    }
}