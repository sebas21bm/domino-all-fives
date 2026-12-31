using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.Rules;

namespace DominoAllFives.DataAccess.Repositories
{
    /// <summary>Stores match outcomes and account totals in the same transaction.</summary>
    public sealed class MatchHistoryRepository
    {
        private const string InProgress = "InProgress";
        private const string Completed = "Completed";
        private const string Cancelled = "Cancelled";

        private readonly DominoAllFivesEntities _context;

        public MatchHistoryRepository(DominoAllFivesEntities context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public int Start(int hostId, int capacity, int target)
        {
            MatchHistory game = new MatchHistory
            {
                IdHost = hostId,
                MaxPlayers = checked((byte)capacity),
                TargetPoints = checked((short)target),
                MatchDate = DateTime.UtcNow,
                Status = InProgress
            };
            _context.MatchHistory.Add(game);
            _context.SaveChanges();
            return game.IdGame;
        }

        public List<MatchHistory> GetCompleted(int playerId, int beforeMatchId)
        {
            IQueryable<MatchHistory> games = _context.MatchHistory.AsNoTracking()
                .Include(game => game.MatchParticipant.Select(entry => entry.Player))
                .Where(game => game.Status == Completed)
                .Where(game => game.MatchParticipant.Any(entry => entry.IdPlayer == playerId));
            if (beforeMatchId != 0)
            {
                IQueryable<MatchHistory> cursor = games.Where(row => row.IdGame == beforeMatchId);
                games = games.Where(game => cursor.Any(row => game.MatchDate < row.MatchDate ||
                    (game.MatchDate == row.MatchDate && game.IdGame < beforeMatchId)));
            }

            return games.OrderByDescending(game => game.MatchDate)
                .ThenByDescending(game => game.IdGame)
                .Take(ServiceLimits.HistoryPageSize + 1)
                .ToList();
        }

        public bool Cancel(int gameId)
        {
            return _context.Database.ExecuteSqlCommand(
                "UPDATE dbo.MatchHistory SET Status = @p0 WHERE IdGame = @p1 AND Status = @p2",
                Cancelled, gameId, InProgress) == 1;
        }

        public string GetStatus(int gameId)
        {
            return _context.MatchHistory.Where(game => game.IdGame == gameId)
                .Select(game => game.Status).Single();
        }

        public void Complete(
            int gameId,
            DateTime finishedAt,
            (bool GuestWon, List<MatchParticipant> Participants) result,
            Action beforeCommit = null)
        {
            using (DbContextTransaction transaction = _context.Database.BeginTransaction())
            {
                int changed = _context.Database.ExecuteSqlCommand(
                    "UPDATE dbo.MatchHistory SET Status = @p0, MatchDate = @p1, GuestWon = @p2 " +
                    "WHERE IdGame = @p3 AND Status = @p4",
                    Completed, finishedAt, result.GuestWon, gameId, InProgress);
                if (changed == 0)
                {
                    if (GetStatus(gameId) != Completed)
                    {
                        throw new DataException("The match is not available for completion.");
                    }
                    return;
                }

                foreach (MatchParticipant participant in result.Participants.OrderBy(
                    item => item.IdPlayer))
                {
                    participant.IdGame = gameId;
                    _context.MatchParticipant.Add(participant);
                    UpdateStatistics(participant, finishedAt);
                }
                _context.SaveChanges();
                beforeCommit?.Invoke();
                transaction.Commit();
            }
        }

        private void UpdateStatistics(MatchParticipant participant, DateTime finishedAt)
        {
            int won = participant.Position == 1 ? 1 : 0;
            int changed = _context.Database.ExecuteSqlCommand(
                "UPDATE dbo.PlayerStats SET GamesPlayed = GamesPlayed + 1, " +
                "GamesWon = GamesWon + @p0, TotalPointsScored = TotalPointsScored + @p1, " +
                "LastVictoryDate = CASE WHEN @p0 = 1 AND " +
                "(LastVictoryDate IS NULL OR LastVictoryDate < @p2) THEN @p2 ELSE LastVictoryDate END " +
                "WHERE IdPlayer = @p3", won, participant.Score, finishedAt, participant.IdPlayer);
            if (changed != 1)
            {
                throw new DataException("Missing statistics for a match participant.");
            }
        }
    }
}
