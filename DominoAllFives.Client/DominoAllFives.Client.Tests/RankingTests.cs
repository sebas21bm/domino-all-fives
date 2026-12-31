using System;
using System.Collections.Generic;
using DominoAllFives.Client.WPF.Models;
using DominoAllFivesService;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public sealed class RankingTests
    {
        [Test]
        public void Ranking_RemoteEntriesAndPosition_CombinesBothValues()
        {
            // Arrange
            List<RankingEntry> entries = new List<RankingEntry>
            {
                new RankingEntry
                {
                    Rank = 1,
                    Username = "leader",
                    GamesWon = 20
                }
            };
            // Act
            Ranking ranking = new Ranking(entries, 7);
            // Assert
            Assert.That(ReferenceEquals(ranking.TopPlayers, entries)
                && ranking.CurrentPlayerRank == 7, Is.True);
        }

        [Test]
        public void Ranking_EmptyLeaderboard_PreservesPositionWithoutVictories()
        {
            // Arrange
            List<RankingEntry> entries = new List<RankingEntry>();

            // Act
            Ranking ranking = new Ranking(entries, 0);

            // Assert
            Assert.That((ranking.TopPlayers.Count, ranking.CurrentPlayerRank), Is.EqualTo((0, 0)));
        }

        [Test]
        public void Ranking_MissingLeaderboard_RejectsNullInsteadOfReportingNoPlayers()
        {
            // Arrange
            List<RankingEntry> entries = null;

            void CreateRanking()
            {
                new Ranking(entries, 0);
            }

            // Act
            TestDelegate create = CreateRanking;

            // Assert
            Assert.That(create, Throws.ArgumentNullException.With.Property(
                "ParamName").EqualTo("topPlayers"));
        }
    }
}
