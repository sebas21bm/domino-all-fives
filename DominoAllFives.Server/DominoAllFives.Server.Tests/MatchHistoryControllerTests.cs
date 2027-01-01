using System;
using System.Collections.Generic;
using System.Linq;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Gameplay;
using NUnit.Framework;
using Models = DominoAllFives.DataAccess.Models;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public class MatchHistoryControllerTests
    {
        [TestCase(false, DominoAllFives.Contracts.Gameplay.MatchSaveStatus.Failed)]
        [TestCase(true, DominoAllFives.Contracts.Gameplay.MatchSaveStatus.Unconfirmed)]
        public void UnreachableDatabase_UsesCommitBoundary(bool requested,
            DominoAllFives.Contracts.Gameplay.MatchSaveStatus expected)
        {
            // Arrange
            bool commitRequested = requested;

            // Act
            MatchSaveStatus status = MatchHistoryController.UnreachableSaveStatus(commitRequested);

            // Assert
            Assert.That(status, Is.EqualTo(expected));
        }

        [Test]
        public void GetParticipants_MixedMatch_PreservesTiesAndExcludesGuestWinner()
        {
            // Arrange
            List<PlayerScore> scores = new List<PlayerScore>
            {
                new PlayerScore
                {
                    PlayerId = 4,
                    Points = 205
                },
                new PlayerScore
                {
                    PlayerId = 1,
                    Points = 150
                },
                new PlayerScore
                {
                    PlayerId = 2,
                    Points = 150
                },
                new PlayerScore
                {
                    PlayerId = 3,
                    Points = 90
                }
            };
            HashSet<int> accounts = new HashSet<int> { 1, 2, 3 };

            // Act
            List<Models.MatchParticipant> participants =
                MatchHistoryController.GetParticipants(scores, accounts);

            // Assert
            Assert.That(participants.Select(item => new int[]
            {
                item.IdPlayer, item.Score, item.Position.Value
            }), Is.EqualTo(new[] { new[] { 1, 150, 2 }, new[] { 2, 150, 2 }, new[] { 3, 90, 4 } }));
        }

        [Test]
        public void GetParticipants_AboveTarget_PreservesFullScore()
        {
            // Arrange
            List<PlayerScore> scores = new List<PlayerScore>
            {
                new PlayerScore
                {
                    PlayerId = 1,
                    Points = 205
                },
                new PlayerScore
                {
                    PlayerId = 2,
                    Points = 180
                }
            };

            // Act
            Models.MatchParticipant winner = MatchHistoryController.GetParticipants(
                scores, new HashSet<int> { 1, 2 }).Single(item => item.Position == 1);

            // Assert
            Assert.That(winner.Score, Is.EqualTo(205));
        }

        [TestCase(MatchStatus.Completed, 1, true)]
        [TestCase(MatchStatus.Cancelled, 1, false)]
        [TestCase(MatchStatus.Completed, 2, false)]
        [TestCase(MatchStatus.Completed, 0, false)]
        public void HasValidWinner_FinalScores_RequiresOneWinningParticipant(
            MatchStatus phase, int winnerId, bool expected)
        {
            // Arrange
            MatchResult result = new MatchResult
            {
                Phase = phase,
                WinnerIds = winnerId == 0 ? new List<int>() : new List<int> { winnerId },
                Scores = new List<PlayerScore>
                {
                    new PlayerScore
                    {
                        PlayerId = 1,
                        Points = 205
                    },
                    new PlayerScore
                    {
                        PlayerId = 2,
                        Points = 100
                    }
                }
            };

            // Act
            bool valid = MatchHistoryController.HasValidWinner(result);

            // Assert
            Assert.That(valid, Is.EqualTo(expected));
        }

        [TestCase(100, 100, false)]
        [TestCase(100, -1, false)]
        [TestCase(32767, 0, true)]
        [TestCase(32768, 0, false)]
        public void HasValidWinner_ScoreBoundaries_RequiresUniqueMaximumInRange(
            int winnerPoints, int otherPoints, bool expected)
        {
            // Arrange
            MatchResult result = new MatchResult
            {
                Phase = MatchStatus.Completed,
                WinnerIds = new List<int> { 1 },
                Scores = new List<PlayerScore>
                {
                    new PlayerScore
                    {
                        PlayerId = 1,
                        Points = winnerPoints
                    },
                    new PlayerScore
                    {
                        PlayerId = 2,
                        Points = otherPoints
                    }
                }
            };

            // Act
            bool valid = MatchHistoryController.HasValidWinner(result);

            // Assert
            Assert.That(valid, Is.EqualTo(expected));
        }

        [Test]
        public void HasValidWinner_DuplicatePlayer_RejectsResult()
        {
            // Arrange
            MatchResult result = new MatchResult
            {
                Phase = MatchStatus.Completed,
                WinnerIds = new List<int> { 1 },
                Scores = new List<PlayerScore>
                {
                    new PlayerScore
                    {
                        PlayerId = 1,
                        Points = 205
                    },
                    new PlayerScore
                    {
                        PlayerId = 1,
                        Points = 10
                    }
                }
            };

            // Act
            bool valid = MatchHistoryController.HasValidWinner(result);

            // Assert
            Assert.That(valid, Is.False);
        }

        [Test]
        public void HasValidWinner_MultipleWinners_RejectsResult()
        {
            // Arrange
            MatchResult result = new MatchResult
            {
                Phase = MatchStatus.Completed,
                WinnerIds = new List<int> { 1, 2 },
                Scores = new List<PlayerScore>
                {
                    new PlayerScore
                    {
                        PlayerId = 1,
                        Points = 205
                    },
                    new PlayerScore
                    {
                        PlayerId = 2,
                        Points = 200
                    }
                }
            };

            // Act
            bool valid = MatchHistoryController.HasValidWinner(result);

            // Assert
            Assert.That(valid, Is.False);
        }

        [Test]
        public void CreateRecord_DeletedAccount_PreservesCurrentUsernameAndFinalScore()
        {
            // Arrange
            Models.MatchHistory game = new Models.MatchHistory
            {
                IdGame = 35,
                GuestWon = true,
                MatchDate = new DateTime(2026, 12, 29, 18, 30, 0)
            };
            game.MatchParticipant.Add(new Models.MatchParticipant
            {
                Player = new Models.Player
                {
                    IsDeleted = true,
                    Username = "Current"
                },
                Position = 2,
                Score = 150
            });

            // Act
            MatchRecord record = MatchHistoryController.CreateRecord(game);

            // Assert
            Assert.That(new object[]
            {
                record.MatchId, record.GuestWon, record.Participants.Single().Username,
                record.Participants.Single().Score, record.Participants.Single().Position
            }, Is.EqualTo(new object[] { 35, true, "Current", 150, 2 }));
        }
    }
}
