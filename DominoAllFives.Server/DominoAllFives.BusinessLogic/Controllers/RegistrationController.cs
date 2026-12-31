using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Security;
using DominoAllFives.BusinessLogic.Validation;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Interfaces;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Player = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>Creates player accounts and their initial statistics.</summary>
    public class RegistrationController
    {
        internal const string VerificationPurpose = "Registration";

        /// <summary>
        /// Reserves a send, submits it to SMTP and activates it after acceptance.
        /// </summary>
        public int SendRegistrationCode(
            AccountRegistration registrationData, Guid verificationContext)
        {
            RegistrationValidator.Validate(registrationData);
            EmailVerification.ValidateContext(verificationContext);

            void ValidateRegistrationBeforeReservation()
            {
                using (DominoAllFivesEntities context = new DominoAllFivesEntities())
                {
                    ValidateAvailability(registrationData, new PlayerRepository(context));
                }
            }

            VerificationTarget target = new VerificationTarget(
                registrationData.Email, VerificationPurpose, verificationContext);
            return EmailVerification.Send(
                target,
                registrationData.PreferredLanguageId,
                beforeReserve: ValidateRegistrationBeforeReservation);
        }

        /// <summary>
        /// Validates registration, persists the account and statistics and opens the session.
        /// </summary>
        /// <param name = "registrationData">The information required to create the account.</param>
        /// <param name = "verificationContext">The identifier used to request the code.</param>
        /// <param name = "verificationCode">The code received by the player.</param>
        /// <returns>The created account with its server session key.</returns>
        /// <exception cref = "System.ArgumentNullException">
        /// The registration data is null.
        /// </exception>
        /// <exception cref = "RegistrationRuleException">
        /// Registration violates an account rule.
        /// </exception>
        public PlayerAccount Register(
            AccountRegistration registrationData, Guid verificationContext, string verificationCode)
        {
            RegistrationValidator.Validate(registrationData);
            EmailVerification.ValidateContext(verificationContext);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                VerificationCodeRepository codes = new VerificationCodeRepository(context);
                VerificationCode challenge = codes.FindForUpdate(
                    registrationData.Email, VerificationPurpose);
                VerificationTarget target = new VerificationTarget(
                    registrationData.Email, VerificationPurpose, verificationContext);
                EmailVerification.VerifyChallenge(
                    (context, transaction), challenge, target, verificationCode);

                IPlayerRepository playerRepository = new PlayerRepository(context);
                IPlayerStatsRepository playerStatsRepository = new PlayerStatsRepository(context);
                ValidateAvailability(registrationData, playerRepository);
                Player player = CreatePlayer(registrationData);
                PlayerStats playerStats = new PlayerStats
                {
                    GamesWon = 0,
                    GamesPlayed = 0,
                    TotalPointsScored = 0,
                    LastVictoryDate = null,
                    Player = player
                };
                playerRepository.Add(player);
                playerStatsRepository.Add(playerStats);
                challenge.IsUsed = true;
                challenge.Player = player;
                SaveRegistration(context);

                return CommitRegistration(player, transaction);
            }
        }

        private static PlayerAccount CommitRegistration(
            Player player, DbContextTransaction transaction)
        {
            AccountAccessStatus accessStatus = AccountAccessStatus.FromStoredState(
                player.IsDeleted,
                player.IsBanned);
            PlayerAccount account = PlayerAccount.FromStoredAccount(
                player.IdPlayer,
                player.Username,
                player.PreferredLanguageId,
                accessStatus);
            // Reserve the session while the new account is still locked by the insert.
            string sessionKey = SessionManager.CreateSession(player.IdPlayer);
            bool committed = false;
            try
            {
                account.SetSessionKey(sessionKey);
                transaction.Commit();
                committed = true;
                return account;
            }
            finally
            {
                if (!committed)
                {
                    SessionManager.RemoveSession(sessionKey);
                }
            }
        }

        private static void SaveRegistration(DominoAllFivesEntities context)
        {
            try
            {
                context.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                && SqlErrors.IsUniqueViolation(sql))
            {
                if (sql.Message.Contains(SqlErrors.UsernameConstraint))
                {
                    throw new RegistrationRuleException(RegistrationIssue.UsernameAlreadyExists);
                }

                if (sql.Message.Contains(SqlErrors.ActiveEmailConstraint))
                {
                    throw new RegistrationRuleException(RegistrationIssue.EmailAlreadyExists);
                }

                throw;
            }
        }

        private static void ValidateAvailability(
            AccountRegistration registrationData,
            IPlayerRepository playerRepository)
        {
            if (playerRepository.UsernameExists(registrationData.Username))
            {
                throw new RegistrationRuleException(RegistrationIssue.UsernameAlreadyExists);
            }

            if (playerRepository.EmailExists(registrationData.Email))
            {
                throw new RegistrationRuleException(RegistrationIssue.EmailAlreadyExists);
            }
        }

        private static Player CreatePlayer(AccountRegistration registrationData)
        {
            return new Player
            {
                Username = registrationData.Username,
                Email = registrationData.Email,
                PasswordHash = PasswordHasher.HashPassword(registrationData.Password),
                ProfilePicture = null,
                IsGuest = false,
                IsBanned = false,
                ExpulsionCount = 0,
                PreferredLanguageId = registrationData.PreferredLanguageId,
                IsDeleted = false,
                DeletedAt = null
            };
        }
    }
}
