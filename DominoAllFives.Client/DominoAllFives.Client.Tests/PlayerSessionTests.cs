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

            // Act
            TestDelegate start = () => session.StartGuest(guestId, "GUEST_7", "test-key", participationId);

            // Assert
            Assert.That(start, Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property("ParamName").EqualTo("participationId"));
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
            Assert.That(new object[] { session.GuestId, session.ParticipationId, session.Username,
                session.SessionKey }, Is.All.Null);
        }
    }
}
