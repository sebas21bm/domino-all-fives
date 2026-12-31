using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Gameplay;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class MatchCallbackRegistryTests
    {
        private const int PlayerId = 93611;
        private const int MatchId = 93612;
        private string _sessionKey;
        private MatchCallbackRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new MatchCallbackRegistry();
            _sessionKey = SessionManager.CreateSession(PlayerId);
        }

        [TearDown]
        public void TearDown()
        {
            SessionManager.RemoveSession(_sessionKey);
        }

        [Test]
        public void RefreshConnection_CurrentRegistration_AcceptsHeartbeat()
        {
            // Arrange
            MatchCallbackRegistration current = Register();

            // Act
            bool refreshed = _registry.RefreshConnection(current);

            // Assert
            Assert.That(refreshed, Is.True);
        }

        [Test]
        public void RefreshConnection_RemovedRegistration_RejectsLateResponse()
        {
            // Arrange
            MatchCallbackRegistration previous = Register();
            _registry.Remove(previous);

            // Act
            bool refreshed = _registry.RefreshConnection(previous);

            // Assert
            Assert.That(refreshed, Is.False);
        }

        [Test]
        public void RefreshConnection_EndedSession_RejectsLateResponse()
        {
            // Arrange
            MatchCallbackRegistration previous = Register();
            SessionManager.RemoveSession(_sessionKey);

            // Act
            bool refreshed = _registry.RefreshConnection(previous);

            // Assert
            Assert.That(refreshed, Is.False);
        }

        [Test]
        public void Remove_ReplacedChannel_PreservesNewRegistration()
        {
            // Arrange
            MatchCallbackRegistration previous = Register();
            MatchCallbackRegistration current = Register();

            // Act
            _registry.Remove(previous);

            // Assert
            Assert.That(_registry.GetCallbacks(MatchId), Is.EqualTo(new[] { current }));
        }

        [Test]
        public void RefreshConnection_ReplacedChannel_RejectsOldHeartbeat()
        {
            // Arrange
            MatchCallbackRegistration previous = Register();
            Register();

            // Act
            bool refreshed = _registry.RefreshConnection(previous);

            // Assert
            Assert.That(refreshed, Is.False);
        }

        [Test]
        public void RemoveSession_ActiveRegistration_RemovesCallback()
        {
            // Arrange
            Register();

            // Act
            _registry.RemoveSession(_sessionKey);

            // Assert
            Assert.That(_registry.GetCallbacks(MatchId), Is.Empty);
        }

        private MatchCallbackRegistration Register()
        {
            MatchCallbackRegistration registration = new MatchCallbackRegistration(
                MatchId, PlayerId, new Callback(), _sessionKey);
            _registry.Register(registration);
            return registration;
        }

        private sealed class Callback : IMatchCallback
        {
            public void OnMatchChanged(MatchView match)
            {
            }

            public void OnPrivateHandChanged(PlayerHand hand)
            {
            }

            public void OnRoundFinished(RoundResult result)
            {
            }

            public void OnMatchFinished(MatchResult result)
            {
            }
        }
    }
}
