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

        public int SendRecoveryCode(string email, Guid verificationContext)
        {
            ValidateEmail(email);
            EmailVerification.ValidateContext(verificationContext);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                Player player = new PlayerRepository(context).GetByEmail(email);
                if (!CanVerify(player))
                {
                    _logger.LogDebug("Recovery email skipped: {Reason}.",
                        player == null ? "account not found" : "account ineligible");
                    if (player?.IsBanned == true)
                    {
                        throw new AccountRuleException(AccountIssue.Banned);
                    }

                    bool unavailable = player != null || context.Player
                        .Where(candidate => candidate.Email == email)
                        .Any(candidate => candidate.IsDeleted);
                    throw new AccountRuleException(unavailable
                        ? AccountIssue.RecoveryUnavailable : AccountIssue.PlayerNotFound);
                }

                return SendAccountCode(player.Email, verificationContext, player);
            }
        }

        /// <summary>Checks the challenge without consuming a valid code.</summary>
        public void VerifyRecoveryCode(string email, Guid verificationContext, string code)
        {
            ProcessRecovery(email, verificationContext, code, null);
        }

        public void RecoverPassword(
            string email, Guid verificationContext, string code, string newPassword)
        {
            if (!AccountValidator.IsPasswordValid(newPassword))
            {
                throw new AccountRuleException(AccountIssue.InvalidPassword);
            }

            ProcessRecovery(email, verificationContext, code, newPassword);
        }

        public int SendEmailChangeCode(
            string sessionKey, string email, string password, Guid verificationContext)
        {
            int playerId = SessionManager.GetPlayerId(sessionKey);
            ValidateEmail(email);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                PlayerRepository players = new PlayerRepository(context);
                Player player = players.GetById(playerId);
                ValidateCurrentPassword(player, password);
                ValidateNewEmail(players, player, email);
                return SendAccountCode(email, verificationContext, player, sessionKey);
            }
        }

        public void ChangeEmail(
            string sessionKey, string email, string password,
            (Guid Context, string Code) proof)
        {
            int playerId = SessionManager.GetPlayerId(sessionKey);
            ValidateEmail(email);
            EmailVerification.ValidateContext(proof.Context);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository players = new PlayerRepository(context);
                Player player = players.GetByIdForUpdate(playerId);
                SessionManager.GetPlayerId(sessionKey);
                ValidateCurrentPassword(player, password);
                VerificationCodeRepository codes = new VerificationCodeRepository(context);
                VerificationTarget target = new VerificationTarget(
                    email, ChangeEmailPurpose, proof.Context);
                VerificationCode challenge = GetAccountChallenge(codes, playerId, target);
                EmailVerification.VerifyChallenge(
                    (context, transaction), challenge, target, proof.Code);
                ValidateNewEmail(players, player, email);
                player.Email = email;
                challenge.IsUsed = true;
                codes.InvalidateAccountChallenges(playerId);
                try
                {
                    context.SaveChanges();
                    SessionManager.GetPlayerId(sessionKey);
                    transaction.Commit();
                }
                catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                    && SqlErrors.IsUniqueViolation(sql)
                    && sql.Message.Contains(SqlErrors.ActiveEmailConstraint))
                {
                    throw new RegistrationRuleException(RegistrationIssue.EmailAlreadyExists);
                }
            }
        }

        /// <summary>
        /// Logically deletes a player account after verifying its password.
        /// </summary>
        /// <param name = "sessionKey">The current account session key.</param>
        /// <param name = "password">The current password to verify.</param>
        /// <returns>Players whose friendships or pending requests changed after deletion.</returns>
        /// <exception cref = "AccountRuleException">
        /// The account or password was rejected.
        /// </exception>
        public int[] DeleteAccount(string sessionKey, string password)
        {
            int playerId = SessionManager.GetPlayerId(sessionKey);

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
            }

            int[] changedPeers;
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository playerRepository = new PlayerRepository(context);
                Player player = playerRepository.GetByIdForUpdate(playerId);
                SessionManager.GetPlayerId(sessionKey);
                ValidateCurrentPassword(player, password);

                bool wasDeleted = playerRepository.SoftDelete(playerId);
                if (!wasDeleted)
                {
                    throw new AccountRuleException(AccountIssue.PlayerNotFound);
                }

                SocialRepository socialRepository = new SocialRepository(context);
                int[] friendIds = socialRepository.GetFriendIds(playerId);
                int[] requestPeerIds = socialRepository.GetPendingPeerIds(playerId);
                changedPeers = friendIds.Union(requestPeerIds).ToArray();
                socialRepository.RemoveAllFriendships(playerId);
                socialRepository.CancelAllPendingRequests(playerId);

                new VerificationCodeRepository(context).InvalidateAccountChallenges(playerId);
                context.SaveChanges();
                SessionManager.GetPlayerId(sessionKey);
                transaction.Commit();
            }

            SessionManager.RemoveSession(sessionKey);
            LoginAttempts.ResetAccount(playerId);
            return changedPeers;
        }

        /// <summary>
        /// Changes a player account password after verifying
        /// the current password and validating the new password.
        /// </summary>
        /// <param name = "sessionKey">The current account session key.</param>
        /// <param name = "currentPassword">The current password to verify.</param>
        /// <param name = "newPassword">The new password subject to the creation policy.</param>
        /// <exception cref = "AccountRuleException">
        /// The account or password was rejected.
        /// </exception>
        public void ChangePassword(
            string sessionKey,
            string currentPassword,
            string newPassword)
        {
            int playerId = SessionManager.GetPlayerId(sessionKey);
            ValidatePasswordChange(currentPassword, newPassword);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository playerRepository = new PlayerRepository(context);
                Player player = playerRepository.GetByIdForUpdate(playerId);
                SessionManager.GetPlayerId(sessionKey);
                ValidateCurrentPassword(player, currentPassword);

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
                SessionManager.GetPlayerId(sessionKey);
                transaction.Commit();
            }
        }

        private static void ProcessRecovery(
            string email, Guid verificationContext, string code, string newPassword)
        {
            ValidateEmail(email);
            EmailVerification.ValidateContext(verificationContext);
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                PlayerRepository players = new PlayerRepository(context);
                Player found = players.GetByEmail(email);
                if (found == null)
                {
                    throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
                }

                Player player = players.GetByIdForUpdate(found.IdPlayer);
                if (player == null || !CanVerify(player) || player.Email != found.Email)
                {
                    throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
                }

                VerificationCodeRepository codes = new VerificationCodeRepository(context);
                VerificationTarget target = new VerificationTarget(
                    player.Email, RecoveryPurpose, verificationContext);
                VerificationCode challenge = GetAccountChallenge(codes, player.IdPlayer, target);
                EmailVerification.VerifyChallenge((context, transaction), challenge, target, code);
                if (newPassword == null)
                {
                    transaction.Commit();
                    return;
                }

                player.PasswordHash = PasswordHasher.HashPassword(newPassword);
                challenge.IsUsed = true;
                codes.InvalidateAccountChallenges(player.IdPlayer);
                context.SaveChanges();
                string previousSessionKey = SessionManager.FindPlayerSessionKey(player.IdPlayer);
                transaction.Commit();
                if (previousSessionKey != null)
                {
                    SessionManager.RemoveSession(previousSessionKey);
                }
            }
        }

        private static int SendAccountCode(
            string email, Guid verificationContext, Player snapshot, string sessionKey = null)
        {
            string purpose = sessionKey == null ? RecoveryPurpose : ChangeEmailPurpose;

            Player LoadAccountForVerification(DominoAllFivesEntities context)
            {
                Player current = new PlayerRepository(context).GetByIdForUpdate(snapshot.IdPlayer);
                if (sessionKey != null)
                {
                    SessionManager.GetPlayerId(sessionKey);
                }

                if (!CanVerify(current) || current.Email != snapshot.Email
                    || current.PasswordHash != snapshot.PasswordHash)
                {
                    throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
                }

                return current;
            }

            return EmailVerification.Send(
                new VerificationTarget(email, purpose, verificationContext),
                snapshot.PreferredLanguageId,
                LoadAccountForVerification);
        }

        private static VerificationCode GetAccountChallenge(
            VerificationCodeRepository codes, int playerId, VerificationTarget target)
        {
            VerificationCode challenge = codes.FindForUpdate(target.Email, target.Purpose);
            if (challenge?.IdPlayer != playerId)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
            }

            return challenge;
        }

        private static void ValidateCurrentPassword(Player player, string password)
        {
            if (!CanVerify(player))
            {
                throw new AccountRuleException(AccountIssue.PlayerNotFound);
            }

            if (!PasswordHasher.VerifyPassword(password, player.PasswordHash))
            {
                throw new AccountRuleException(AccountIssue.IncorrectCurrentPassword);
            }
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

        private static void ValidatePasswordChange(string currentPassword, string newPassword)
        {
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
