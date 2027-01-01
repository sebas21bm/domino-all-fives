using System;
using DominoAllFives.Client.WPF.Models;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public sealed class PlayerSessionTests
    {
        [Test]
        public void StartGuest_ValidSession_ParticipatesWithoutAccount()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            Guid guestId = Guid.NewGuid();

            // Act
            session.StartGuest(guestId, "GUEST_7", "test-key", -7);

            // Assert
            Assert.That((session.GuestId, session.ParticipationId, session.PlayerId,
                session.HasServerSession, session.HasAccountSession),
                Is.EqualTo(((Guid?)guestId, (int?)-7, (int?)null, true, false)));
        }

        [TestCase(0)]
        [TestCase(7)]
        public void StartGuest_NonNegativeParticipationId_RejectsIdentity(int participationId)
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            Guid guestId = Guid.NewGuid();

            void StartGuestSession()
            {
                session.StartGuest(guestId, "GUEST_7", "test-key", participationId);
            }

            // Act
            TestDelegate start = StartGuestSession;

            // Assert
            Assert.That(start, Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property("ParamName").EqualTo("participationId"));
        }

        [Test]
        public void StartGuest_ExistingAccount_ReplacesAccountIdentityAndLanguage()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.Start(12, "Player", "pt-BR", "account-key");
            Guid guestId = Guid.NewGuid();

            // Act
            session.StartGuest(guestId, "GUEST_7", "guest-key", -7);

            // Assert
            Assert.That((session.PlayerId, session.PreferredLanguageId, session.GuestId,
                session.ParticipationId, session.Username, session.SessionKey),
                Is.EqualTo(((int?)null, (string)null,
                    (Guid?)guestId, (int?)-7, "GUEST_7", "guest-key")));
        }

        [Test]
        public void Start_ExistingGuest_ReplacesTemporaryIdentityWithAccount()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.StartGuest(Guid.NewGuid(), "GUEST_7", "guest-key", -7);

            // Act
            session.Start(12, "Player", "pt-BR", "account-key");

            // Assert
            Assert.That((session.GuestId, session.PlayerId, session.ParticipationId,
                session.Username, session.PreferredLanguageId, session.SessionKey),
                Is.EqualTo(((Guid?)null, (int?)12, (int?)12, "Player", "pt-BR", "account-key")));
        }

        [TestCase(null, "guest-key", "username")]
        [TestCase("", "guest-key", "username")]
        [TestCase(" ", "guest-key", "username")]
        [TestCase("GUEST_7", null, "sessionKey")]
        [TestCase("GUEST_7", "", "sessionKey")]
        [TestCase("GUEST_7", " ", "sessionKey")]
        public void StartGuest_InvalidCredentials_IdentifiesInvalidParameter(
            string username, string sessionKey, string parameter)
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.Start(12, "Player", "pt-BR", "account-key");
            Guid guestId = Guid.NewGuid();

            void StartGuestSession()
            {
                session.StartGuest(guestId, username, sessionKey, -7);
            }

            // Act
            TestDelegate start = StartGuestSession;

            // Assert
            Assert.That(start, Throws.TypeOf<ArgumentException>()
                .With.Property("ParamName").EqualTo(parameter));
        }

        [TestCase(null, "guest-key", "username")]
        [TestCase("", "guest-key", "username")]
        [TestCase(" ", "guest-key", "username")]
        [TestCase("GUEST_7", null, "sessionKey")]
        [TestCase("GUEST_7", "", "sessionKey")]
        [TestCase("GUEST_7", " ", "sessionKey")]
        public void StartGuest_InvalidCredentials_PreservesAccount(
            string username, string sessionKey, string parameter)
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.Start(12, "Player", "pt-BR", "account-key");
            Guid guestId = Guid.NewGuid();

            // Act
            string rejectedParameter = null;
            try
            {
                session.StartGuest(guestId, username, sessionKey, -7);
            }
            catch (ArgumentException exception)
            {
                rejectedParameter = exception.ParamName;
            }

            // Assert
            Assert.That((rejectedParameter, session.GuestId, session.PlayerId, session.ParticipationId,
                session.Username, session.PreferredLanguageId, session.SessionKey),
                Is.EqualTo((parameter, (Guid?)null, (int?)12, (int?)12, "Player", "pt-BR", "account-key")));
        }

        [Test]
        public void StartGuest_EmptyGuestId_RejectsIdentity()
        {
            // Arrange
            PlayerSession session = new PlayerSession();

            void StartEmptyGuestSession()
            {
                session.StartGuest(Guid.Empty, "GUEST_7", "guest-key", -7);
            }

            // Act
            TestDelegate start = StartEmptyGuestSession;

            // Assert
            Assert.That(start, Throws.TypeOf<ArgumentException>()
                .With.Property("ParamName").EqualTo("guestId"));
        }

        [Test]
        public void Clear_GuestSession_RemovesTemporaryIdentity()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.StartGuest(Guid.NewGuid(), "GUEST_7", "test-key", -7);

            // Act
            session.Clear();

            // Assert
            Assert.That(new object[]
            {
                session.GuestId,
                session.ParticipationId,
                session.Username,
                session.SessionKey
            }, Is.All.Null);
        }
    }
}
