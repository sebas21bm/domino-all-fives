using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;

namespace DominoAllFives.BusinessLogic.Security
{
    /// <summary>Generates codes and checks persisted, purpose-bound challenges.</summary>
    internal static class EmailVerification
    {
        internal const int LifetimeSeconds = 120;
        private const int MaximumAttempts = 3;
        private const int CodeLength = 6;
        private const int UniformByteLimit = 250;
        private const int MinimumKeyBytes = 32;
        private const string KeyVariable = "DOMINO_VERIFICATION_HMAC_KEY";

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
            byte[] randomBytes = new byte[CodeLength];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                do
                {
                    generator.GetBytes(randomBytes);
                }
                while (randomBytes.Any(value => value >= UniformByteLimit));
            }

            char[] digits = new char[CodeLength];
            for (int index = 0; index < digits.Length; index++)
            {
                digits[index] = (char)('0' + randomBytes[index] % 10);
            }

            return new string(digits);
        }

        internal static string ProtectCode(
            byte[] key, string email, string purpose, Guid verificationContext, string code)
        {
            string input = string.Join("\n", purpose, email, verificationContext.ToString("N"), code);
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
                ProtectCode(key, previous.TargetEmail, previous.Purpose,
                    previous.VerificationContext.Value, code),
                previous.CodeHash));

            return code;
        }

        internal static RegistrationIssue? CheckState(
            VerificationCode challenge, string email, string purpose, Guid verificationContext,
            DateTime nowUtc)
        {
            if (challenge == null || challenge.VerificationContext != verificationContext
                || !string.Equals(challenge.TargetEmail, email, StringComparison.Ordinal)
                || !string.Equals(challenge.Purpose, purpose, StringComparison.Ordinal))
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
            if (code != null && code.Length == CodeLength && code.All(digit => digit >= '0' && digit <= '9'))
            {
                string verifier = ProtectCode(key, challenge.TargetEmail, challenge.Purpose,
                    challenge.VerificationContext.Value, code);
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
            VerificationCode challenge, string email, Guid verificationContext,
            string verifier, DateTime nowUtc)
        {
            challenge.TargetEmail = email;
            challenge.VerificationContext = verificationContext;
            challenge.CodeHash = verifier;
            challenge.CreatedAt = nowUtc;
            challenge.ExpiresAt = nowUtc.AddSeconds(LifetimeSeconds);
            challenge.ResendAfter = challenge.ExpiresAt;
            challenge.SendReservation = null;
            challenge.IsUsed = false;
            challenge.AttemptCount = 0;
            challenge.IdPlayer = null;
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
