using System;
using System.Linq;
using System.Data.Entity;
using System.Net.Mail;
using DominoAllFives.BusinessLogic.Email;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.DataAccess.Repositories;
using System.Security.Cryptography;
using System.Text;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.Rules;

namespace DominoAllFives.BusinessLogic.Security
{
    /// <summary>Generates codes and checks persisted, purpose-bound challenges.</summary>
    internal static class EmailVerification
    {
        private const int MaximumAttempts = 3;
        private const int DecimalDigitCount = 10;
        private const int UniformByteLimit = (byte.MaxValue + 1) / DecimalDigitCount
            * DecimalDigitCount;
        private const int MinimumKeyBytes = 32;
        private const string KeyVariable = "DOMINO_VERIFICATION_HMAC_KEY";

        internal static int Send(
            VerificationTarget target,
            string language,
            Func<DominoAllFivesEntities, Player> validateOwner = null,
            Action beforeReserve = null)
        {
            ValidateContext(target.Context);
            GmailTransport transport = CreateMailTransport();
            beforeReserve?.Invoke();
            Guid reservation = Guid.NewGuid();
            byte[] key = LoadVerificationKey();
            string code;
            string verifier;
            try
            {
                VerificationCode previous = ReserveSend(
                    target, reservation, validateOwner);
                code = EmailVerification.GenerateReplacementCode(previous, key);
                verifier = EmailVerification.ProtectCode(
                    key, target, code);
            }
            finally
            {
                Array.Clear(key, 0, key.Length);
            }

            SendCode(transport, target.Email, language, code);
            ActivateCode(target, reservation, verifier, validateOwner);
            return ServiceLimits.VerificationLifetimeSeconds;
        }

        internal static void VerifyChallenge(
            (DominoAllFivesEntities Context, DbContextTransaction Transaction) store,
            VerificationCode challenge,
            VerificationTarget target,
            string code)
        {
            RegistrationIssue? issue = EmailVerification.CheckState(
                challenge, target, DateTime.UtcNow);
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
                store.Context.SaveChanges();
                store.Transaction.Commit();
                throw new RegistrationRuleException(issue.Value);
            }
        }

        internal static void ValidateContext(Guid verificationContext)
        {
            if (verificationContext == Guid.Empty)
            {
                throw new RegistrationRuleException(RegistrationIssue.VerificationRequired);
            }
        }

        internal static byte[] LoadKey()
        {
            string configuredKey = Environment.GetEnvironmentVariable(KeyVariable);
            if (!string.IsNullOrWhiteSpace(configuredKey))
            {
                byte[] key = Convert.FromBase64String(configuredKey);
                if (key.Length >= MinimumKeyBytes)
                {
                    return key;
                }

                Array.Clear(key, 0, key.Length);
            }

            throw new InvalidOperationException("Email verification protection is not configured.");
        }

        internal static string GenerateCode()
        {
            byte[] randomBytes = new byte[ServiceLimits.VerificationCodeLength];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                do
                {
                    generator.GetBytes(randomBytes);
                }
                while (randomBytes.Any(value => value >= UniformByteLimit));
            }

            char[] digits = new char[ServiceLimits.VerificationCodeLength];
            for (int index = 0; index < digits.Length; index++)
            {
                digits[index] = (char)('0' + randomBytes[index] % DecimalDigitCount);
            }

            return new string(digits);
        }

        internal static string ProtectCode(
            byte[] key, VerificationTarget target, string code)
        {
            string input = string.Join(
                "\n", target.Purpose, target.Email, target.Context.ToString("N"), code);
            using (HMACSHA256 hmac = new HMACSHA256(key))
            {
                return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(input)));
            }
        }

        internal static string GenerateReplacementCode(VerificationCode previous, byte[] key)
        {
            string code;
            do
            {
                code = GenerateCode();
            }
            while (previous.VerificationContext.HasValue && Matches(
                ProtectCode(key, GetTarget(previous), code),
                previous.CodeHash));

            return code;
        }

        internal static RegistrationIssue? CheckState(
            VerificationCode challenge, VerificationTarget target, DateTime nowUtc)
        {
            if (challenge == null || challenge.VerificationContext != target.Context
                || !string.Equals(challenge.TargetEmail, target.Email, StringComparison.Ordinal)
                || !string.Equals(challenge.Purpose, target.Purpose, StringComparison.Ordinal))
            {
                return RegistrationIssue.VerificationRequired;
            }

            if (challenge.IsUsed)
            {
                return RegistrationIssue.VerificationUnavailable;
            }

            if (challenge.AttemptCount >= MaximumAttempts)
            {
                return RegistrationIssue.VerificationAttemptsExhausted;
            }

            if (nowUtc >= challenge.ExpiresAt)
            {
                return RegistrationIssue.VerificationExpired;
            }

            return null;
        }

        internal static RegistrationIssue? CheckCode(
            VerificationCode challenge, byte[] key, string code)
        {
            bool IsDecimalDigit(char digit)
            {
                return digit >= '0' && digit <= '9';
            }

            if (code != null && code.Length == ServiceLimits.VerificationCodeLength
                && code.All(IsDecimalDigit))
            {
                string verifier = ProtectCode(key, GetTarget(challenge), code);
                if (Matches(verifier, challenge.CodeHash))
                {
                    return null;
                }
            }

            challenge.AttemptCount++;
            if (challenge.AttemptCount >= MaximumAttempts)
            {
                return RegistrationIssue.VerificationAttemptsExhausted;
            }

            return RegistrationIssue.VerificationIncorrect;
        }

        internal static bool CanSend(VerificationCode challenge, DateTime nowUtc)
        {
            return challenge == null || nowUtc >= challenge.ResendAfter.Value;
        }

        internal static void Activate(
            VerificationCode challenge, VerificationTarget target, string verifier, DateTime nowUtc)
        {
            challenge.TargetEmail = target.Email;
            challenge.VerificationContext = target.Context;
            challenge.CodeHash = verifier;
            challenge.CreatedAt = nowUtc;
            challenge.ExpiresAt = nowUtc.AddSeconds(ServiceLimits.VerificationLifetimeSeconds);
            challenge.ResendAfter = challenge.ExpiresAt;
            challenge.SendReservation = null;
            challenge.IsUsed = false;
            challenge.AttemptCount = 0;
            challenge.IdPlayer = null;
        }

        private static VerificationTarget GetTarget(VerificationCode challenge)
        {
            return new VerificationTarget(
                challenge.TargetEmail, challenge.Purpose, challenge.VerificationContext.Value);
        }

        private static VerificationCode ReserveSend(
            VerificationTarget target,
            Guid reservation,
            Func<DominoAllFivesEntities, Player> validateOwner)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                using (DbContextTransaction transaction = context.Database.BeginTransaction())
                {
                    Player owner = validateOwner?.Invoke(context);
                    VerificationCodeRepository codes = new VerificationCodeRepository(context);
                    VerificationCode challenge = codes.FindForUpdate(
                        target.Email, target.Purpose);
                    DateTime nowUtc = DateTime.UtcNow;
                    if (!EmailVerification.CanSend(challenge, nowUtc))
                    {
                        throw new RegistrationRuleException(RegistrationIssue.VerificationWait);
                    }

                    if (challenge?.VerificationContext == target.Context)
                    {
                        throw new RegistrationRuleException(
                            RegistrationIssue.VerificationUnavailable);
                    }

                    DateTime expiresAt = nowUtc.AddSeconds(
                        ServiceLimits.VerificationLifetimeSeconds);
                    if (challenge == null)
                    {
                        challenge = new VerificationCode
                        {
                            TargetEmail = target.Email,
                            Purpose = target.Purpose,
                            CodeHash = string.Empty,
                            CreatedAt = nowUtc,
                            ExpiresAt = expiresAt,
                            IsUsed = true
                        };
                        codes.Add(challenge);
                    }

                    challenge.SendReservation = reservation;
                    if (owner != null)
                    {
                        challenge.IdPlayer = owner.IdPlayer;
                    }
                    challenge.ResendAfter = expiresAt;
                    context.SaveChanges();
                    transaction.Commit();
                    return challenge;
                }
            }
        }

        private static void ActivateCode(
            VerificationTarget target,
            Guid reservation,
            string verifier,
            Func<DominoAllFivesEntities, Player> validateOwner)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                Player owner = validateOwner?.Invoke(context);
                VerificationCode challenge = new VerificationCodeRepository(context)
                    .FindForUpdate(target.Email, target.Purpose);
                DateTime nowUtc = DateTime.UtcNow;
                if (challenge == null || challenge.SendReservation != reservation
                    || EmailVerification.CanSend(challenge, nowUtc))
                {
                    throw new RegistrationRuleException(
                        RegistrationIssue.VerificationMailUncertain);
                }

                EmailVerification.Activate(challenge, target, verifier, nowUtc);
                challenge.IdPlayer = owner?.IdPlayer;
                context.SaveChanges();
                transaction.Commit();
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
            GmailTransport transport, string email, string language, string code)
        {
            string subject;
            switch (language)
            {
                case "es-MX":
                    subject = "Domino All Fives - Código de verificación";
                    break;
                case "pt-BR":
                    subject = "Domino All Fives - Código de verificação";
                    break;
                default:
                    subject = "Domino All Fives - Verification code";
                    break;
            }

            try
            {
                transport.Send(new MailAddress(email), subject, code);
            }
            catch (SmtpException ex)
            {
                // Preserve diagnostics without copying the recipient or server response.
                RegistrationIssue issue = ex.StatusCode == SmtpStatusCode.GeneralFailure
                    ? RegistrationIssue.VerificationMailUncertain
                    : RegistrationIssue.VerificationMailRejected;
                RegistrationRuleException failure = new RegistrationRuleException(issue);
                failure.Data["SmtpStatus"] = ex.StatusCode.ToString();
                throw failure;
            }
            catch (TimeoutException)
            {
                RegistrationRuleException failure = new RegistrationRuleException(
                    RegistrationIssue.VerificationMailUncertain);
                failure.Data["SmtpStatus"] = "Timeout";
                throw failure;
            }
        }

        private static bool Matches(string verifier, string storedVerifier)
        {
            if (verifier.Length != storedVerifier.Length)
            {
                return false;
            }

            int difference = 0;
            for (int index = 0; index < verifier.Length; index++)
            {
                difference |= verifier[index] ^ storedVerifier[index];
            }

            return difference == 0;
        }
    }
}
