using System;
using System.Collections.Generic;
using System.Linq;
using DominoAllFives.DataAccess.Interfaces;
using DominoAllFives.DataAccess.Models;

namespace DominoAllFives.DataAccess.Repositories
{
    /// <summary>
    /// Provides Entity Framework persistence operations
    /// for player statistics.
    /// </summary>
    public class PlayerStatsRepository : IPlayerStatsRepository
    {
        private readonly DominoAllFivesEntities _context;

        /// <summary>
        /// Initializes a new repository with the specified
        /// database context.
        /// </summary>
        /// <param name = "databaseContext">
        /// The database context used by the repository.
        /// </param>
        public PlayerStatsRepository(DominoAllFivesEntities databaseContext)
        {
            _context = databaseContext ?? throw new ArgumentNullException(nameof(databaseContext));
        }

        /// <inheritdoc/>
        public PlayerStats GetByPlayerId(int playerId)
        {
            return _context.PlayerStats.FirstOrDefault(stats => stats.IdPlayer == playerId);
        }

        /// <inheritdoc/>
        public IEnumerable<PlayerStats> GetTopByGamesWon(int limit)
        {
            return RankedPlayers()
                .OrderByDescending(stats => stats.GamesWon)
                .ThenByDescending(stats => stats.LastVictoryDate)
                .ThenBy(stats => stats.Player.Username)
                .Take(limit)
                .ToList();
        }

        /// <inheritdoc/>
        public void Add(PlayerStats playerStatsToAdd)
        {
            _context.PlayerStats.Add(playerStatsToAdd);
        }

        /// <inheritdoc/>
        public int GetRankByPlayerId(int playerId)
        {
            IQueryable<PlayerStats> players = RankedPlayers();
            return players
                .Where(current => current.IdPlayer == playerId)
                .Select(current => 1 + players.Count(other =>
                    other.GamesWon > current.GamesWon ||
                    (other.GamesWon == current.GamesWon &&
                        (other.LastVictoryDate > current.LastVictoryDate ||
                         (other.LastVictoryDate.HasValue && !current.LastVictoryDate.HasValue) ||
                         (other.LastVictoryDate == current.LastVictoryDate &&
                          string.Compare(other.Player.Username, current.Player.Username) < 0)))))
                .FirstOrDefault();
        }

        private IQueryable<PlayerStats> RankedPlayers()
        {
            return _context.PlayerStats
                .Where(stats => !stats.Player.IsGuest)
                .Where(stats => stats.GamesWon > 0);
        }
    }
}
