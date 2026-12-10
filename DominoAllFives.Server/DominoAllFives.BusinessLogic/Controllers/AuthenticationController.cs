using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Security;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Interfaces;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Player = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>Authenticates accounts and enforces their access restrictions.</summary>
    public class AuthenticationController
    {
        /// <summary>
        /// Authenticates credentials and reconstructs the stored account.
        /// </summary>
        /// <param name = "credentials">The credentials supplied by the player.</param>
        /// <returns>The authenticated account without a session key.</returns>
        /// <exception cref = "AccountRuleException">The account cannot sign in.</exception>
        public PlayerAccount LoginWithAccount(Credentials credentials)
        {
            ValidateCredentials(credentials);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                IPlayerRepository playerRepository = new PlayerRepository(context);
                Player player = playerRepository.GetByUsernameOrEmail(
                    credentials.EmailOrUsername);
                if (player == null)
                {
                    throw new AccountRuleException(AccountIssue.InvalidCredentials);
                }

                AccountAccessStatus accessStatus = AccountAccessStatus.FromStoredState(
                    player.IsDeleted,
                    player.IsBanned);
                ValidateAccountCanLogin(player, credentials.Password, accessStatus);
                return PlayerAccount.FromStoredAccount(
                    player.IdPlayer,
                    player.Username,
                    player.PreferredLanguageId,
                    accessStatus);
            }
        }

        private static void ValidateAccountCanLogin(
            Player player,
            string password,
            AccountAccessStatus accessStatus)
        {
            LoginStatus loginStatus = accessStatus.EnsureCanLogin();
            if (loginStatus == LoginStatus.InvalidCredentials
                || !PasswordHasher.VerifyPassword(password, player.PasswordHash))
            {
                throw new AccountRuleException(AccountIssue.InvalidCredentials);
            }

            if (loginStatus == LoginStatus.Banned)
            {
                throw new AccountRuleException(AccountIssue.Banned);
            }
        }

        private static void ValidateCredentials(Credentials credentials)
        {
            if (credentials == null
                || credentials.Validate()
                != LoginStatus.None)
            {
                throw new AccountRuleException(AccountIssue.InvalidCredentials);
            }
        }
    }
}
