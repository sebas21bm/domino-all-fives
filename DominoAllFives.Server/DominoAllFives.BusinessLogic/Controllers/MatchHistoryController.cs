using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Gameplay;
using DominoAllFives.DataAccess.Repositories;
using Microsoft.Extensions.Logging;
using Models = DominoAllFives.DataAccess.Models;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>Records a match once and retrieves the authenticated player's history.</summary>
    public sealed class MatchHistoryController
    {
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

        public static bool IsPersistenceFailure(Exception error)
        {
            return error is SqlException
                || error is EntityException || error is DbUpdateException ||
                error is DataException || error is TimeoutException
                    || error is InvalidOperationException ||
                error is System.Data.Entity.Validation.DbEntityValidationException;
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
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    void MarkCommitRequested()
                    {
                        commitRequested = true;
                    }

                    Save(result, finishedAt, MarkCommitRequested);
                    return MatchSaveStatus.Saved;
                }
                catch (Exception ex) when (IsPersistenceFailure(ex))
                {
                    _logger.LogError(
                        ex, "Game {GameId} save attempt {Attempt} failed.", _gameId, attempt);
                    if (!IsTransient(ex))
                    {
                        break;
                    }
                }
            }
            return ResolveOutcome(commitRequested);
        }

        public void Cancel()
        {
            try
            {
                using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
                {
                    new MatchHistoryRepository(context).Cancel(_gameId);
                }
            }
            catch (Exception ex) when (IsPersistenceFailure(ex))
            {
                _logger.LogError(ex, "Unable to cancel game {GameId}.", _gameId);
            }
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
            bool HasInvalidScore(PlayerScore score)
            {
                return score == null || score.Points < 0 || score.Points > short.MaxValue;
            }

            if (result?.Phase != MatchStatus.Completed || result.WinnerIds?.Count != 1 ||
                result.Scores == null || result.Scores.Count < 2 ||
                result.Scores.Any(HasInvalidScore) ||
                result.Scores.Select(
                    score => score.PlayerId).Distinct().Count() != result.Scores.Count)
            {
                return false;
            }
            int highest = result.Scores.Max(score => score.Points);

            bool IsWinningScore(PlayerScore score)
            {
                return score.PlayerId == result.WinnerIds[0] && score.Points == highest;
            }

            return result.Scores.Count(score => score.Points == highest) == 1 &&
                result.Scores.Any(IsWinningScore);
        }

        internal static MatchSaveStatus UnreachableSaveStatus(bool commitRequested)
        {
            return commitRequested ? MatchSaveStatus.Unconfirmed : MatchSaveStatus.Failed;
        }

        private static bool IsTransient(Exception error)
        {
            Exception cause = error.GetBaseException();
            SqlException sql = cause as SqlException;
            return cause is TimeoutException || (sql != null &&
                (sql.Number == -2 || sql.Number == 1205
                    || sql.Number == 10054 || sql.Number == 64));
        }

        private void Save(MatchResult result, DateTime finishedAt, Action beforeCommit)
        {
            using (Models.DominoAllFivesEntities context = new Models.DominoAllFivesEntities())
            {
                MatchHistoryRepository repository = new MatchHistoryRepository(context);
                repository.Complete(_gameId, finishedAt, !_accounts.Contains(result.WinnerIds[0]),
                    GetParticipants(result.Scores, _accounts), beforeCommit);
            }
        }

        private MatchSaveStatus ResolveOutcome(bool commitRequested)
        {
            try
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
            catch (Exception ex) when (IsPersistenceFailure(ex))
            {
                _logger.LogError(ex, "Unable to confirm the result of game {GameId}.", _gameId);
                return UnreachableSaveStatus(commitRequested);
            }
        }
    }
}
