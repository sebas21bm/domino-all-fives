using System;
using System.Data.SqlClient;
using System.Data.Entity;
using System.Linq;
using DominoAllFives.DataAccess.Interfaces;
using DominoAllFives.DataAccess.Models;

namespace DominoAllFives.DataAccess.Repositories
{
    /// <summary>
    /// Provides Entity Framework persistence operations for player accounts.
    /// </summary>
    public class PlayerRepository : IPlayerRepository
    {
        private readonly DominoAllFivesEntities _context;

        /// <summary>
        /// Initializes a new instance of the repository with the specified database context.
        /// </summary>
        /// <param name = "databaseContext">
        /// The database context used by the repository.
        /// </param>
        public PlayerRepository(DominoAllFivesEntities databaseContext)
        {
            _context = databaseContext
                ?? throw new ArgumentNullException(nameof(databaseContext));
        }

        /// <inheritdoc/>
        public Player GetByUsernameOrEmail(string identifier)
        {
            return _context.Player.AsNoTracking()
                .Where(player => player.Username == identifier
                    || (!player.IsDeleted && player.Email == identifier))
                .OrderBy(player => player.IsDeleted)
                .ThenByDescending(player => player.Username == identifier)
                .FirstOrDefault();
        }

        public Player GetByEmail(string email)
        {
            return _context.Player.AsNoTracking()
                .Where(player => !player.IsDeleted)
                .SingleOrDefault(player => player.Email == email);
        }

        public Player GetByIdForUpdate(int playerId)
        {
            const string Query = "SELECT * FROM dbo.Player WITH (UPDLOCK) WHERE IdPlayer = @id";
            return _context.Player.SqlQuery(
                Query, new SqlParameter("@id", playerId)).SingleOrDefault();
        }

        /// <inheritdoc/>
        public Player GetById(int playerId)
        {
            return _context.Player.FirstOrDefault(player => player.IdPlayer == playerId);
        }

        /// <inheritdoc/>
        public bool UsernameExists(string username)
        {
            return _context.Player.Any(player => player.Username == username);
        }

        /// <inheritdoc/>
        public bool EmailExists(string email)
        {
            return _context.Player
                .Where(player => !player.IsDeleted)
                .Any(player => player.Email == email);
        }

        /// <inheritdoc/>
        public void Add(Player playerToAdd)
        {
            _context.Player.Add(playerToAdd);
        }

        /// <inheritdoc/>
        public bool UpdateUsername(int playerId, string username)
        {
            bool wasUpdated = false;
            Player player =
                _context.Player.FirstOrDefault(
                currentPlayer => currentPlayer.IdPlayer == playerId);
            if (player != null && !player.IsDeleted)
            {
                player.Username = username;
                wasUpdated = true;
            }

            return wasUpdated;
        }

        /// <inheritdoc/>
        public bool UpdateProfilePicture(int playerId, string profilePictureFileName)
        {
            bool wasUpdated = false;
            Player player =
                _context.Player.FirstOrDefault(
                currentPlayer => currentPlayer.IdPlayer == playerId);
            if (player != null && !player.IsDeleted)
            {
                player.ProfilePicture = profilePictureFileName;
                wasUpdated = true;
            }

            return wasUpdated;
        }

        /// <inheritdoc/>
        public bool SoftDelete(int playerId)
        {
            bool wasDeleted = false;
            Player player =
                _context.Player.FirstOrDefault(
                currentPlayer => currentPlayer.IdPlayer == playerId);
            if (player != null && !player.IsDeleted)
            {
                player.IsDeleted = true;
                player.DeletedAt = DateTime.UtcNow;
                wasDeleted = true;
            }

            return wasDeleted;
        }

        /// <inheritdoc/>
        public bool UpdatePassword(int playerId, string passwordHash)
        {
            bool wasUpdated = false;
            Player player =
                _context.Player.FirstOrDefault(
                currentPlayer => currentPlayer.IdPlayer == playerId);
            if (player != null && !player.IsDeleted)
            {
                player.PasswordHash = passwordHash;
                wasUpdated = true;
            }

            return wasUpdated;
        }
    }
}
