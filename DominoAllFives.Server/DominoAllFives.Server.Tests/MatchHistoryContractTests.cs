using System;
using System.IO;
using System.Runtime.Serialization;
using DominoAllFives.Contracts.Domain;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public class MatchHistoryContractTests
    {
        [Test]
        public void Serialize_EmptyHistory_ReturnsEmptyCollection()
        {
            // Arrange
            MatchHistory history = new MatchHistory();
            // Act
            MatchHistory restored = RoundTrip(history);
            // Assert
            Assert.That(restored.Matches, Is.Empty);
        }

        [Test]
        public void Serialize_GuestVictory_PreservesAccountScoreAndActualPosition()
        {
            // Arrange
            DateTime end = new DateTime(2026, 12, 29, 18, 30, 0, DateTimeKind.Utc);
            MatchHistory history = new MatchHistory();
            MatchRecord match = new MatchRecord
            {
                MatchId = 35,
                PlayedAt = end,
                GuestWon = true
            };
            match.Participants.Add(new MatchParticipantRecord
            {
                Username = "Player",
                Score = 150,
                Position = 2
            });
            history.Matches.Add(match);

            // Act
            MatchRecord restored = RoundTrip(history).Matches[0];
            MatchParticipantRecord player = restored.Participants[0];

            // Assert
            Assert.That(new object[]
            {
                restored.MatchId, restored.PlayedAt, restored.GuestWon, restored.Participants.Count,
                player.Username, player.Score, player.Position
            }, Is.EqualTo(new object[] { 35, end, true, 1, "Player", 150, 2 }));
        }

        private static MatchHistory RoundTrip(MatchHistory history)
        {
            DataContractSerializer serializer = new DataContractSerializer(typeof(MatchHistory));
            using (MemoryStream stream = new MemoryStream())
            {
                serializer.WriteObject(stream, history);
                stream.Position = 0;
                return (MatchHistory)serializer.ReadObject(stream);
            }
        }
    }
}
