using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Net.Mail;
using DominoAllFives.BusinessLogic.Email;
using DominoAllFives.BusinessLogic.Exceptions;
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

        /// <summary>Reserves a send, submits it to SMTP and activates it after acceptance.</summary>
        public int SendRegistrationCode(AccountRegistration registrationData, Guid verificationContext)
        {
            RegistrationValidator.Validate(registrationData);
            ValidateContext(verificationContext);
            GmailTransport transport = CreateMailTransport();
            Guid reservation = Guid.NewGuid();
            byte[] key = LoadVerificationKey();
            string code;
            string verifier;
            try
            {
                VerificationCode previous = ReserveSend(registrationData, verificationContext, reservation);
                code = EmailVerification.GenerateReplacementCode(previous, key);
                verifier = EmailVerification.ProtectCode(
                    key, registrationData.Email, VerificationPurpose, verificationContext, code);
            }
            finally
            {
                Array.Clear(key, 0, key.Length);
            }

            SendCode(transport, registrationData, code);
            ActivateCode(registrationData.Email, verificationContext, reservation, verifier);
            return EmailVerification.LifetimeSeconds;
        }

        /// <summary>
        /// Validates registration and persists the account and statistics together.
        /// </summary>
        /// <param name = "registrationData">The information required to create the account.</param>
        /// <param name = "verificationContext">The identifier used to request the code.</param>
        /// <param name = "verificationCode">The code received by the player.</param>
        /// <returns>The created account without a session key.</returns>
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
            ValidateContext(verificationContext);

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                VerificationCodeRepository codes = new VerificationCodeRepository(context);
                VerificationCode challenge = codes.FindForUpdate(
                    registrationData.Email, VerificationPurpose);
                VerifyChallenge(context, transaction, challenge, registrationData.Email,
                    verificationContext, verificationCode);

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
                transaction.Commit();

                AccountAccessStatus accessStatus = AccountAccessStatus.FromStoredState(
                    player.IsDeleted,
                    player.IsBanned);
                return PlayerAccount.FromStoredAccount(
                    player.IdPlayer,
                    player.Username,
                    player.PreferredLanguageId,
                    accessStatus);
            }
        }

        private static VerificationCode ReserveSend(
            AccountRegistration registrationData, Guid verificationContext, Guid reservation)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                ValidateAvailability(registrationData, new PlayerRepository(context));
                using (DbContextTransaction transaction = context.Database.BeginTransaction())
                {
                    VerificationCodeRepository codes = new VerificationCodeRepository(context);
                    VerificationCode challenge = codes.FindForUpdate(
                        registrationData.Email, VerificationPurpose);
                    DateTime nowUtc = DateTime.UtcNow;
                    if (!EmailVerification.CanSend(challenge, nowUtc))
                    {
                        throw new RegistrationRuleException(RegistrationIssue.VerificationWait);
                    }

                    if (challenge?.VerificationContext == verificationContext)
                    {
                        throw new RegistrationRuleException(RegistrationIssue.VerificationUnavailable);
                    }

                    if (challenge == null)
                    {
                        challenge = new VerificationCode
                        {
                            TargetEmail = registrationData.Email,
                            Purpose = VerificationPurpose,
                            CodeHash = string.Empty,
                            CreatedAt = nowUtc,
                            ExpiresAt = nowUtc.AddSeconds(EmailVerification.LifetimeSeconds),
                            IsUsed = true
                        };
                        codes.Add(challenge);
                    }

                    challenge.SendReservation = reservation;
                    challenge.ResendAfter = nowUtc.AddSeconds(EmailVerification.LifetimeSeconds);
                    context.SaveChanges();
                    transaction.Commit();
                    return challenge;
                }
            }
        }

        private static void ActivateCode(
            string email, Guid verificationContext, Guid reservation, string verifier)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                VerificationCode challenge = new VerificationCodeRepository(context)
                    .FindForUpdate(email, VerificationPurpose);
                DateTime nowUtc = DateTime.UtcNow;
                if (challenge == null || challenge.SendReservation != reservation
                    || EmailVerification.CanSend(challenge, nowUtc))
                {
                    throw new RegistrationRuleException(RegistrationIssue.VerificationMailUncertain);
                }

                EmailVerification.Activate(challenge, email, verificationContext, verifier, nowUtc);
                context.SaveChanges();
                transaction.Commit();
            }
        }

        private static void VerifyChallenge(
            DominoAllFivesEntities context, DbContextTransaction transaction,
            VerificationCode challenge, string email, Guid verificationContext, string code)
        {
            RegistrationIssue? issue = EmailVerification.CheckState(
                challenge, email, VerificationPurpose, verificationContext, DateTime.UtcNow);
            if (issue.HasValue)
            {
                throw new RegistrationRuleException(issue.Value);
            }

            byte[] key = LoadVerificationKey();
            try
            {
                issue = EmailVerification.CheckCode(challenge, key, code);
            }
            finally
            {
                Array.Clear(key, 0, key.Length);
            }

            if (issue.HasValue)
            {
                context.SaveChanges();
                transaction.Commit();
                throw new RegistrationRuleException(issue.Value);
            }
        }

        private static byte[] LoadVerificationKey()
        {
            try
            {
                return EmailVerification.LoadKey();
            }
            catch (InvalidOperationException)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailUnavailable);
            }
            catch (FormatException)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailUnavailable);
            }
        }

        private static GmailTransport CreateMailTransport()
        {
            try
            {
                return new GmailTransport();
            }
            catch (InvalidOperationException)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailUnavailable);
            }
            catch (FormatException)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailUnavailable);
            }
        }

        private static void SendCode(
            GmailTransport transport, AccountRegistration registrationData, string code)
        {
            string subject;
            switch (registrationData.PreferredLanguageId)
            {
                case "es-MX":
                    subject = "Domino All Fives - Código de registro";
                    break;
                case "pt-BR":
                    subject = "Domino All Fives - Código de cadastro";
                    break;
                default:
                    subject = "Domino All Fives - Registration code";
                    break;
            }

            try
            {
                transport.Send(new MailAddress(registrationData.Email), subject, code);
            }
            catch (SmtpException ex) when (ex.StatusCode == SmtpStatusCode.GeneralFailure)
            {
                // The server may have accepted the message. Keep the resend cooldown.
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailUncertain);
            }
            catch (TimeoutException)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailUncertain);
            }
            catch (SmtpException)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationMailRejected);
            }
        }

        private static void ValidateContext(Guid verificationContext)
        {
            if (verificationContext == Guid.Empty)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
            }
        }

        private static void SaveRegistration(DominoAllFivesEntities context)
        {
            try
            {
                context.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                && (sql.Number == 2601 || sql.Number == 2627))
            {
                if (sql.Message.IndexOf("'UQ_Player_Username'", StringComparison.Ordinal) >= 0)
                {
                    throw new RegistrationRuleException(RegistrationIssue.UsernameAlreadyExists);
                }

                if (sql.Message.IndexOf("'UQ_Player_Email_Active'", StringComparison.Ordinal) >= 0)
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
