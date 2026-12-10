using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Security;
using DominoAllFives.BusinessLogic.Validation;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Interfaces;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>
    /// Coordinates operations related to player account management.
    /// </summary>
    public class AccountController
    {
        private const string RecoveryPurpose = "PasswordRecovery";
        private const string ChangeEmailPurpose = "EmailChange";
        private readonly ILogger<AccountController> _logger;
        public AccountController(ILogger<AccountController> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SendRecoveryCode(string email, Guid verificationContext)
        {
            if (!RegistrationValidator.IsDeliveryAddress(email) || verificationContext == Guid.Empty)
            {
                return;
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                Player player = new PlayerRepository(context).GetByEmail(email);
                if (CanVerify(player))
                {
                    SendAccountCode(player.Email, RecoveryPurpose, verificationContext, player);
                }
            }
        }

        public void RecoverPassword(string email, Guid verificationContext, string code, string newPassword)
        {
            ValidateEmail(email);
            EmailVerification.ValidateContext(verificationContext);
            if (!AccountValidator.IsPasswordValid(newPassword))
            {
                throw new AccountRuleException(AccountIssue.InvalidPassword);
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository players = new PlayerRepository(context);
                Player found = players.GetByEmail(email);
                Player player = found == null ? null : players.GetByIdForUpdate(found.IdPlayer);
                if (!CanVerify(player) || player.Email != found.Email)
                {
                    throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
                }

                VerificationCodeRepository codes = new VerificationCodeRepository(context);
                VerificationCode challenge = VerifyAccountCode(context, transaction, codes,
                    player.IdPlayer, player.Email, RecoveryPurpose, verificationContext, code);
                player.PasswordHash = PasswordHasher.HashPassword(newPassword);
                challenge.IsUsed = true;
                codes.InvalidateAccountChallenges(player.IdPlayer);
                context.SaveChanges();
                transaction.Commit();
                SessionManager.RemovePlayerSession(player.IdPlayer);
            }
        }

        public int SendEmailChangeCode(int playerId, string email, string password, Guid verificationContext)
        {
            ValidateEmail(email);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                PlayerRepository players = new PlayerRepository(context);
                Player player = RequireCurrentPassword(players.GetById(playerId), password);
                ValidateNewEmail(players, player, email);
                return SendAccountCode(email, ChangeEmailPurpose, verificationContext, player);
            }
        }

        public void ChangeEmail(int playerId, string email, string password, Guid verificationContext, string code)
        {
            ValidateEmail(email);
            EmailVerification.ValidateContext(verificationContext);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository players = new PlayerRepository(context);
                Player player = RequireCurrentPassword(players.GetByIdForUpdate(playerId), password);
                VerificationCodeRepository codes = new VerificationCodeRepository(context);
                VerificationCode challenge = VerifyAccountCode(context, transaction, codes,
                    playerId, email, ChangeEmailPurpose, verificationContext, code);
                ValidateNewEmail(players, player, email);
                player.Email = email;
                challenge.IsUsed = true;
                codes.InvalidateAccountChallenges(playerId);
                try
                {
                    context.SaveChanges();
                    transaction.Commit();
                }
                catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                    && (sql.Number == 2601 || sql.Number == 2627)
                    && sql.Message.Contains("'UQ_Player_Email_Active'"))
                {
                    throw new RegistrationRuleException(RegistrationIssue.EmailAlreadyExists);
                }
            }
        }

        private static int SendAccountCode(string email, string purpose, Guid verificationContext, Player snapshot)
        {
            return EmailVerification.Send(email, purpose, snapshot.PreferredLanguageId, verificationContext,
                context =>
                {
                    Player current = new PlayerRepository(context).GetByIdForUpdate(snapshot.IdPlayer);
                    if (!CanVerify(current) || current.Email != snapshot.Email
                        || current.PasswordHash != snapshot.PasswordHash)
                    {
                        throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
                    }

                    return current;
                });
        }

        private static VerificationCode VerifyAccountCode(
            DominoAllFivesEntities context, DbContextTransaction transaction, VerificationCodeRepository codes,
            int playerId, string email, string purpose, Guid verificationContext, string code)
        {
            VerificationCode challenge = codes.FindForUpdate(email, purpose);
            if (challenge?.IdPlayer != playerId)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
            }

            EmailVerification.VerifyChallenge(context, transaction, challenge, email, purpose, verificationContext, code);
            return challenge;
        }

        private static Player RequireCurrentPassword(Player player, string password)
        {
            if (!CanVerify(player))
            {
                throw new AccountRuleException(AccountIssue.PlayerNotFound);
            }

            if (!PasswordHasher.VerifyPassword(password, player.PasswordHash))
            {
                throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
            }

            return player;
        }

        private static bool CanVerify(Player player)
        {
            return player != null && !player.IsDeleted && !player.IsBanned && !player.IsGuest;
        }

        private static void ValidateEmail(string email)
        {
            if (!RegistrationValidator.IsDeliveryAddress(email))
            {
                throw new RegistrationRuleException(RegistrationIssue.InvalidEmail);
            }
        }

        private static void ValidateNewEmail(PlayerRepository players, Player player, string email)
        {
            if (string.Equals(player.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                throw new AccountRuleException(AccountIssue.EmailUnchanged);
            }

            if (players.EmailExists(email))
            {
                throw new RegistrationRuleException(RegistrationIssue.EmailAlreadyExists);
            }
        }

        /// <summary>
        /// Logically deletes a player account after verifying its password.
        /// </summary>
        /// <param name = "playerId">The account identifier.</param>
        /// <param name = "password">The current password to verify.</param>
        /// <exception cref = "ArgumentOutOfRangeException">The player identifier is invalid.</exception>
        /// <exception cref = "AccountRuleException">The account or password was rejected.</exception>
        public void DeleteAccount(int playerId, string password)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository playerRepository = new PlayerRepository(context);
                Player player = playerRepository.GetByIdForUpdate(playerId);
                if (player == null || player.IsDeleted)
                {
                    throw new AccountRuleException(AccountIssue.PlayerNotFound);
                }

                if (!PasswordHasher.VerifyPassword(password, player.PasswordHash))
                {
                    throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
                }

                bool wasDeleted = playerRepository.SoftDelete(playerId);
                if (!wasDeleted)
                {
                    throw new AccountRuleException(AccountIssue.PlayerNotFound);
                }

                context.Database.ExecuteSqlCommand(
                    "DELETE FROM dbo.Friendship WHERE IdPlayer1 = @id OR IdPlayer2 = @id",
                    new SqlParameter("@id", playerId));
                foreach (FriendRequest request in context.FriendRequest.Where(request =>
                    (request.IdSender == playerId || request.IdReceiver == playerId)
                    && request.State == "Pending"))
                {
                    request.State = "Cancelled";
                }

                new VerificationCodeRepository(context).InvalidateAccountChallenges(playerId);
                context.SaveChanges();
                transaction.Commit();
            }

            SessionManager.RemovePlayerSession(playerId);
        }

        /// <summary>
        /// Changes a player account password after verifying
        /// the current password and validating the new password.
        /// </summary>
        /// <param name = "playerId">The account identifier.</param>
        /// <param name = "currentPassword">The current password to verify.</param>
        /// <param name = "newPassword">The new password subject to the creation policy.</param>
        /// <exception cref = "ArgumentOutOfRangeException">The player identifier is invalid.</exception>
        /// <exception cref = "AccountRuleException">The account or password was rejected.</exception>
        public void ChangePassword(
            int playerId,
            string currentPassword,
            string newPassword)
        {
            ValidatePasswordChange(playerId, currentPassword, newPassword);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository playerRepository = new PlayerRepository(context);
                Player player = playerRepository.GetByIdForUpdate(playerId);
                if (player == null || player.IsDeleted)
                {
                    throw new AccountRuleException(AccountIssue.PlayerNotFound);
                }

                if (!PasswordHasher.VerifyPassword(currentPassword, player.PasswordHash))
                {
                    throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
                }

                if (PasswordHasher.VerifyPassword(newPassword, player.PasswordHash))
                {
                    throw new AccountRuleException(AccountIssue.PasswordUnchanged);
                }

                string newPasswordHash = PasswordHasher.HashPassword(newPassword);
                bool wasUpdated = playerRepository.UpdatePassword(playerId, newPasswordHash);
                if (!wasUpdated)
                {
                    throw new AccountRuleException(AccountIssue.PlayerNotFound);
                }

                new VerificationCodeRepository(context).InvalidateAccountChallenges(playerId);
                context.SaveChanges();
                transaction.Commit();
            }
        }
        private static void ValidatePasswordChange(
            int playerId, string currentPassword, string newPassword)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }
            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
            }

            if (!AccountValidator.IsPasswordValid(newPassword))
            {
                throw new AccountRuleException(AccountIssue.InvalidPassword);
            }
        }
    }
}
