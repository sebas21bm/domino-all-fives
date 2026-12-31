using System.Data.Entity;
using System.Linq;
using DominoAllFives.DataAccess.Interfaces;
using DominoAllFives.DataAccess.Models;

namespace DominoAllFives.DataAccess.Repositories
{
    /// <summary>
    /// Updates an active account inside one Entity Framework context.
    /// </summary>
    public sealed class LanguagePreferenceStore : ILanguagePreferenceStore
    {
        private readonly DominoAllFivesEntities _context = new DominoAllFivesEntities();
        private DbContextTransaction _transaction;

        /// <inheritdoc/>
        public bool LanguageExists(string languageId)
        {
            return _context.Language.Any(language => language.IdLanguage == languageId);
        }

        /// <inheritdoc/>
        public bool UpdatePreferredLanguage(int playerId, string languageId)
        {
            if (_transaction == null)
            {
                _transaction = _context.Database.BeginTransaction();
            }

            Player player = new PlayerRepository(_context).GetByIdForUpdate(playerId);
            if (player == null || player.IsDeleted || player.IsGuest)
            {
                return false;
            }

            player.PreferredLanguageId = languageId;
            return true;
        }

        /// <inheritdoc/>
        public void SaveChanges()
        {
            _context.SaveChanges();
            if (_transaction != null)
            {
                _transaction.Commit();
                _transaction.Dispose();
                _transaction = null;
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            try
            {
                _transaction?.Dispose();
            }
            finally
            {
                _context.Dispose();
            }
        }
    }
}
