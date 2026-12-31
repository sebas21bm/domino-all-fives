using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class SessionManagerTests
    {
        [Test]
        public void CreateSession_ValidPlayer_ResolvesPlayerId()
        {
            // Arrange
            const int PlayerId = 91001;
            string sessionKey = null;
            try
            {
                // Act
                sessionKey = SessionManager.CreateSession(PlayerId);
                int resolvedPlayerId = SessionManager.GetPlayerId(sessionKey);
                // Assert
                Assert.That(resolvedPlayerId, Is.EqualTo(PlayerId));
            }
            finally
            {
                RemoveSessionWhenPresent(sessionKey);
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void CreateSession_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int playerId)
        {
            // Arrange
            int invalidPlayerId = playerId;

            void StartSession()
            {
                SessionManager.CreateSession(invalidPlayerId);
            }

            // Act
            TestDelegate createSession = StartSession;
            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(createSession);
        }

        [Test]
        public void CreateSession_SamePlayerTwice_RejectsWithoutReplacingFirstKey()
        {
            // Arrange
            const int PlayerId = 91002;
            string firstKey = SessionManager.CreateSession(PlayerId);
            try
            {
                // Act
                AccountIssue? duplicate = TryCreateSession(PlayerId);
                int resolvedPlayerId = SessionManager.GetPlayerId(firstKey);
                // Assert
                Assert.That((duplicate, resolvedPlayerId),
                    Is.EqualTo(((AccountIssue?)AccountIssue.ActiveSession, PlayerId)));
            }
            finally
            {
                SessionManager.RemovePlayerSession(PlayerId);
            }
        }

        [Test]
        public void CreateSession_DifferentPlayers_ProducesDifferentKeys()
        {
            // Arrange
            string firstKey = null;
            string secondKey = null;
            try
            {
                // Act
                firstKey = SessionManager.CreateSession(91003);
                secondKey = SessionManager.CreateSession(91004);
                // Assert
                Assert.That(firstKey, Is.Not.EqualTo(secondKey));
            }
            finally
            {
                RemoveSessionWhenPresent(firstKey);
                RemoveSessionWhenPresent(secondKey);
            }
        }

        [Test]
        public void RemoveSession_ExistingSession_ReturnsTrue()
        {
            // Arrange
            string sessionKey = SessionManager.CreateSession(91005);
            // Act
            bool removed = SessionManager.RemoveSession(sessionKey);
            // Assert
            Assert.That(removed, Is.True);
        }

        [Test]
        public void GetPlayerId_NullKey_ThrowsArgumentNullException()
        {
            // Arrange
            string sessionKey = null;

            void ReadPlayerId()
            {
                SessionManager.GetPlayerId(sessionKey);
            }

            // Act
            TestDelegate getPlayerId = ReadPlayerId;
            // Assert
            Assert.Throws<ArgumentNullException>(getPlayerId);
        }

        [TestCase("")]
        [TestCase("   ")]
        public void GetPlayerId_BlankKey_ThrowsArgumentException(string sessionKey)
        {
            // Arrange
            string invalidSessionKey = sessionKey;

            void ReadPlayerId()
            {
                SessionManager.GetPlayerId(invalidSessionKey);
            }

            // Act
            TestDelegate getPlayerId = ReadPlayerId;
            // Assert
            Assert.Throws<ArgumentException>(getPlayerId);
        }

        [Test]
        public void CreateSession_ConcurrentPlayers_PreservesEveryMapping()
        {
            // Arrange
            const int FirstPlayerId = 91100;
            const int PlayerCount = 12;
            ConcurrentDictionary<int, string> sessions =
                new ConcurrentDictionary<int, string>();
            try
            {
                void StartSession(int playerId)
                {
                    sessions[playerId] = SessionManager.CreateSession(playerId);
                }

                // Act
                Parallel.For(
                    FirstPlayerId,
                    FirstPlayerId + PlayerCount,
                    StartSession);

                bool MatchesSession(KeyValuePair<int, string> session)
                {
                    return SessionManager.GetPlayerId(session.Value) == session.Key;
                }

                bool allMappingsAreValid = sessions.All(
                    MatchesSession);
                // Assert
                Assert.That(allMappingsAreValid, Is.True);
            }
            finally
            {
                foreach (string sessionKey in sessions.Values)
                {
                    RemoveSessionWhenPresent(sessionKey);
                }
            }
        }

        [Test]
        public async Task CreateSession_ConcurrentSamePlayer_OnlyOneSucceeds()
        {
            // Arrange
            const int PlayerId = 91007;
            using (ManualResetEventSlim start = new ManualResetEventSlim(false))
            {
                Task<AccountIssue?> first = Task.Run(CreateAfterSignal);
                Task<AccountIssue?> second = Task.Run(CreateAfterSignal);
                try
                {
                    // Act
                    start.Set();
                    AccountIssue?[] results = await Task.WhenAll(first, second);
                    // Assert
                    Assert.That(results,
                        Is.EquivalentTo(new AccountIssue?[] { null, AccountIssue.ActiveSession }));
                }
                finally
                {
                    SessionManager.RemovePlayerSession(PlayerId);
                }

                AccountIssue? CreateAfterSignal()
                {
                    start.Wait();
                    return TryCreateSession(PlayerId);
                }
            }
        }

        [Test]
        public void RemoveSession_LateLogoutOfOldKey_LeavesReplacementOnline()
        {
            // Arrange
            const int PlayerId = 91008;
            string oldKey = SessionManager.CreateSession(PlayerId);
            SessionManager.RemoveSession(oldKey);
            string currentKey = SessionManager.CreateSession(PlayerId);
            try
            {
                // Act
                bool removedOldKey = SessionManager.RemoveSession(oldKey);
                int currentPlayerId = SessionManager.GetPlayerId(currentKey);
                // Assert
                Assert.That((removedOldKey, currentPlayerId, SessionManager.GetPresence(PlayerId)),
                    Is.EqualTo((false, PlayerId, PlayerPresence.Online)));
            }
            finally
            {
                SessionManager.RemoveSession(currentKey);
            }
        }

        [Test]
        public void GetPresence_SessionCreatedAndRemoved_TransitionsOnlineThenOffline()
        {
            // Arrange
            const int PlayerId = 91009;
            PlayerPresence before = SessionManager.GetPresence(PlayerId);
            // Act
            string sessionKey = SessionManager.CreateSession(PlayerId);
            PlayerPresence during = SessionManager.GetPresence(PlayerId);
            SessionManager.RemoveSession(sessionKey);
            PlayerPresence after = SessionManager.GetPresence(PlayerId);
            // Assert
            Assert.That((before, during, after),
                Is.EqualTo((PlayerPresence.Offline,
                    PlayerPresence.Online, PlayerPresence.Offline)));
        }

        [Test]
        public void RemovePlayerSession_ExistingKey_EndsSessionAndPublishesExactKey()
        {
            // Arrange
            const int PlayerId = 91010;
            string sessionKey = SessionManager.CreateSession(PlayerId);
            bool receivedEndedSession = false;
            SessionManager.SessionEnded += OnSessionEnded;
            try
            {
                // Act
                bool revoked = SessionManager.RemovePlayerSession(PlayerId);
                // Assert
                Assert.That((revoked, receivedEndedSession,
                    SessionManager.RenewSession(sessionKey)),
                    Is.EqualTo((true, true, false)));
            }
            finally
            {
                SessionManager.SessionEnded -= OnSessionEnded;
                SessionManager.RemoveSession(sessionKey);
            }

            void OnSessionEnded(string endedKey)
            {
                if (endedKey == sessionKey)
                {
                    receivedEndedSession = true;
                }
            }
        }

        [Test]
        public void CreateGuestSession_ConcurrentInvitations_ProduceDistinctTemporaryIdentities()
        {
            // Arrange
            const int GuestCount = 8;
            ConcurrentBag<GuestSession> guests = new ConcurrentBag<GuestSession>();
            try
            {
                void CreateGuest(int guestIndex)
                {
                    guests.Add(SessionManager.CreateGuestSession());
                }

                // Act
                Parallel.For(0, GuestCount, CreateGuest);
                int distinctIds = guests.Select(guest => guest.GuestId).Distinct().Count();
                int distinctNames = guests.Select(guest => guest.Username).Distinct().Count();
                int distinctParticipants = guests.Select(
                    guest => guest.ParticipationId).Distinct().Count();

                bool IsValidGuest(GuestSession guest)
                {
                    return guest.GuestId != Guid.Empty
                        && guest.ParticipationId < 0
                        && SessionManager.GetParticipationId(
                            guest.SessionKey) == guest.ParticipationId
                        && guest.Username.StartsWith("GUEST_", StringComparison.Ordinal)
                        && SessionManager.IsGuest(guest.SessionKey);
                }

                bool allValid = guests.All(IsValidGuest);
                // Assert
                Assert.That((distinctIds, distinctNames, distinctParticipants, allValid),
                    Is.EqualTo((GuestCount, GuestCount, GuestCount, true)));
            }
            finally
            {
                foreach (GuestSession guest in guests)
                {
                    SessionManager.RemoveSession(guest.SessionKey);
                }
            }
        }

        [Test]
        public void GetPlayerId_GuestSession_ThrowsGuestNotAllowed()
        {
            // Arrange
            GuestSession guest = SessionManager.CreateGuestSession();
            try
            {
                void ReadPlayerId()
                {
                    SessionManager.GetPlayerId(guest.SessionKey);
                }

                // Act
                TestDelegate getPlayerId = ReadPlayerId;
                // Assert
                Assert.That(getPlayerId,
                    Throws.TypeOf<AccountRuleException>().With.Property(
                        "Issue").EqualTo(AccountIssue.GuestNotAllowed));
            }
            finally
            {
                SessionManager.RemoveSession(guest.SessionKey);
            }
        }

        private static AccountIssue? TryCreateSession(int playerId)
        {
            try
            {
                SessionManager.CreateSession(playerId);
                return null;
            }
            catch (AccountRuleException ex)
            {
                return ex.Issue;
            }
        }

        private static void RemoveSessionWhenPresent(string sessionKey)
        {
            if (!string.IsNullOrWhiteSpace(sessionKey))
            {
                SessionManager.RemoveSession(sessionKey);
            }
        }
    }
}
