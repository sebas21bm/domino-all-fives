using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Gameplay;
using DominoAllFives.DataAccess.Repositories;
using DominoAllFives.Rules;
using Microsoft.Extensions.Logging;
using Models = DominoAllFives.DataAccess.Models;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>Records a match once and retrieves the authenticated player's history.</summary>
    public sealed class MatchHistoryController
    {
        private const int MaximumSaveAttempts = 2;

        private readonly int _gameId;
        private readonly HashSet<int> _accounts;
        private readonly ILogger _logger;

        private MatchHistoryController(int gameId, Lobby lobby, ILogger logger)
        {
            _gameId = gameId;
            _logger = logger;
            _accounts = new HashSet<int>(lobby.Participants
                .Where(player => !player.IsGuest).Select(player => player.PlayerId));
        }

        public static MatchHistoryController Start(Lobby lobby, ILogger logger)
        {
            using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
            {
                MatchHistoryRepository repository = new MatchHistoryRepository(context);
                int gameId = repository.Start(lobby.Host.PlayerId, lobby.Settings.MaxPlayers,
                    lobby.Settings.TargetPoints);
                return new MatchHistoryController(gameId, lobby, logger);
            }
        }

        public static MatchHistory GetHistory(int playerId, int beforeMatchId)
        {
            using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
            {
                MatchHistoryRepository repository = new MatchHistoryRepository(context);
                MatchHistory history = new MatchHistory();
                foreach (Models.MatchHistory game in repository.GetCompleted(
                    playerId, beforeMatchId))
                {
                    history.Matches.Add(CreateRecord(game));
                }
                return history;
            }
        }

        public MatchSaveStatus Finish(MatchResult result, DateTime finishedAt)
        {
            if (result.Phase == MatchStatus.Cancelled)
            {
                Cancel();
                return MatchSaveStatus.NotApplicable;
            }

            if (!HasValidWinner(result))
            {
                _logger.LogError("Invalid winner for game {GameId}.", _gameId);
                Cancel();
                return MatchSaveStatus.InvalidResult;
            }

            bool commitRequested = false;

            void MarkCommitRequested()
            {
                commitRequested = true;
            }

            MatchSaveStatus SaveResult()
            {
                Save(result, finishedAt, MarkCommitRequested);
                return MatchSaveStatus.Saved;
            }

            for (int attempt = 1; attempt <= MaximumSaveAttempts; attempt++)
            {
                bool retry = false;

                MatchSaveStatus HandleSaveFailure(Exception error)
                {
                    _logger.LogError(
                        error, "Game {GameId} save attempt {Attempt} failed.", _gameId, attempt);
                    retry = SqlErrors.IsTransient(error);
                    return MatchSaveStatus.Unconfirmed;
                }

                MatchSaveStatus status = RunPersistence(SaveResult, HandleSaveFailure);
                if (status == MatchSaveStatus.Saved)
                {
                    return status;
                }

                if (!retry)
                {
                    break;
                }
            }

            return ResolveOutcome(commitRequested);
        }

        public void Cancel()
        {
            bool CancelGame()
            {
                using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
                {
                    return new MatchHistoryRepository(context).Cancel(_gameId);
                }
            }

            bool HandleCancelFailure(Exception error)
            {
                _logger.LogError(error, "Unable to cancel game {GameId}.", _gameId);
                return false;
            }

            RunPersistence(CancelGame, HandleCancelFailure);
        }

        internal static MatchRecord CreateRecord(Models.MatchHistory game)
        {
            MatchRecord record = new MatchRecord
            {
                MatchId = game.IdGame,
                PlayedAt = DateTime.SpecifyKind(game.MatchDate, DateTimeKind.Utc),
                GuestWon = game.GuestWon
            };
            foreach (Models.MatchParticipant participant in game.MatchParticipant
                .OrderByDescending(item => item.Score).ThenBy(item => item.IdPlayer))
            {
                record.Participants.Add(new MatchParticipantRecord
                {
                    Username = participant.Player.Username,
                    Score = participant.Score,
                    Position = participant.Position.GetValueOrDefault()
                });
            }
            return record;
        }

        internal static List<Models.MatchParticipant> GetParticipants(
            List<PlayerScore> scores, HashSet<int> accounts)
        {
            List<Models.MatchParticipant> participants = new List<Models.MatchParticipant>();
            foreach (PlayerScore score in scores)
            {
                if (accounts.Contains(score.PlayerId))
                {
                    int ahead = scores.Count(other => other.Points > score.Points);
                    participants.Add(new Models.MatchParticipant
                    {
                        IdPlayer = score.PlayerId,
                        Score = checked((short)score.Points),
                        Position = (byte)(ahead + 1)
                    });
                }
            }
            return participants;
        }

        internal static bool HasValidWinner(MatchResult result)
        {
            if (result?.Phase != MatchStatus.Completed || result.WinnerIds?.Count != 1
                || !HasValidScores(result.Scores))
            {
                return false;
            }

            int highest = result.Scores.Max(score => score.Points);
            int winnerId = result.WinnerIds[0];
            return result.Scores.Count(score => score.Points == highest) == 1
                && result.Scores.Single(score => score.Points == highest).PlayerId == winnerId;
        }

        internal static MatchSaveStatus UnreachableSaveStatus(bool commitRequested)
        {
            return commitRequested ? MatchSaveStatus.Unconfirmed : MatchSaveStatus.Failed;
        }

        private static bool HasValidScores(IReadOnlyCollection<PlayerScore> scores)
        {
            if (scores == null || scores.Count < MatchRules.MinimumPlayers)
            {
                return false;
            }

            HashSet<int> players = new HashSet<int>();
            foreach (PlayerScore score in scores)
            {
                if (score == null || score.Points < 0 || score.Points > short.MaxValue
                    || !players.Add(score.PlayerId))
                {
                    return false;
                }
            }

            return true;
        }

        private static T RunPersistence<T>(Func<T> operation, Func<Exception, T> onFailure)
        {
            try
            {
                return operation();
            }
            catch (SqlException ex)
            {
                return onFailure(ex);
            }
            catch (DataException ex)
            {
                return onFailure(ex);
            }
            catch (TimeoutException ex)
            {
                return onFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                return onFailure(ex);
            }
        }

        private void Save(MatchResult result, DateTime finishedAt, Action beforeCommit)
        {
            using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
            {
                MatchHistoryRepository repository = new MatchHistoryRepository(context);
                bool guestWon = !_accounts.Contains(result.WinnerIds[0]);
                List<Models.MatchParticipant> participants = GetParticipants(
                    result.Scores, _accounts);
                repository.Complete(_gameId, finishedAt, (guestWon, participants), beforeCommit);
            }
        }

        private MatchSaveStatus ResolveOutcome(bool commitRequested)
        {
            MatchSaveStatus ReadOutcome()
            {
                using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
                {
                    MatchHistoryRepository repository = new MatchHistoryRepository(context);
                    if (repository.Cancel(_gameId))
                    {
                        return MatchSaveStatus.Failed;
                    }

                    string status = repository.GetStatus(_gameId);
                    if (status == "Completed")
                    {
                        return MatchSaveStatus.Saved;
                    }
                    return status == "Cancelled"
                        ? MatchSaveStatus.Failed : MatchSaveStatus.Unconfirmed;
                }
            }

            MatchSaveStatus HandleReadFailure(Exception ex)
            {
                _logger.LogError(ex, "Unable to confirm the result of game {GameId}.", _gameId);
                return UnreachableSaveStatus(commitRequested);
            }

            return RunPersistence(ReadOutcome, HandleReadFailure);
        }
    }
}
