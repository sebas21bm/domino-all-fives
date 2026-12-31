using System;
using System.Data.Entity;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Security;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Player = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>Authenticates accounts and enforces their access restrictions.</summary>
    public class AuthenticationController
    {
        private static readonly string unknownPasswordHash =
            PasswordHasher.HashPassword(Guid.NewGuid().ToString());

        /// <summary>
        /// Authenticates credentials and reconstructs the stored account.
        /// </summary>
        /// <param name = "credentials">The credentials supplied by the player.</param>
        /// <returns>The authenticated account with its session key.</returns>
        /// <exception cref = "AccountRuleException">The account cannot sign in.</exception>
        public PlayerAccount LoginWithAccount(Credentials credentials)
        {
            ValidateCredentials(credentials);
            string identifier = credentials.EmailOrUsername.Trim();
            if (identifier.Length > LoginAttempts.MaximumIdentifierLength)
            {
                throw RejectUnknownCredentials(identifier, credentials.Password);
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository playerRepository = new PlayerRepository(context);
                Player candidate = playerRepository.GetByUsernameOrEmail(identifier);
                Player player = null;
                if (candidate != null)
                {
                    player = playerRepository.GetByIdForUpdate(candidate.IdPlayer);
                }

                if (player == null
                    || player.IsDeleted
                    || player.IsGuest
                    || candidate.Email != player.Email
                    || candidate.Username != player.Username)
                {
                    throw RejectUnknownCredentials(identifier, credentials.Password);
                }

                AccountAccessStatus accessStatus = AccountAccessStatus.FromStoredState(
                    player.IsDeleted,
                    player.IsBanned);
                ValidateAccountCanLogin(player, credentials.Password, accessStatus);
                PlayerAccount account = PlayerAccount.FromStoredAccount(
                    player.IdPlayer,
                    player.Username,
                    player.PreferredLanguageId,
                    accessStatus);
                account.SetSessionKey(SessionManager.CreateSession(player.IdPlayer));
                return account;
            }
        }

        private static void ValidateAccountCanLogin(
            Player player,
            string password,
            AccountAccessStatus accessStatus)
        {
            LoginAttempts.ValidateAccountAttempt(player.IdPlayer);
            LoginStatus loginStatus = accessStatus.EnsureCanLogin();
            if (!PasswordHasher.VerifyPassword(password, player.PasswordHash))
            {
                throw new AccountRuleException(LoginAttempts.RecordAccountFailure(player.IdPlayer));
            }

            LoginAttempts.ResetAccount(player.IdPlayer);
            if (loginStatus == LoginStatus.Banned)
            {
                throw new AccountRuleException(AccountIssue.Banned);
            }
        }

        private static AccountRuleException RejectUnknownCredentials(
            string identifier, string password)
        {
            if (LoginAttempts.TryRecordUnknownFailure(identifier, out AccountIssue issue))
            {
                PasswordHasher.VerifyPassword(password, unknownPasswordHash);
            }

            return new AccountRuleException(issue);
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
