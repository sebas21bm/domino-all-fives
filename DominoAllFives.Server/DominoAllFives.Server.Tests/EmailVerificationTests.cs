using System;
using System.Linq;
using System.Security.Cryptography;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Security;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public sealed class EmailVerificationTests
    {
        private const string Email = "player@example.invalid";

        private VerificationCode _challenge;
        private string _code;
        private byte[] _key;

        [SetUp]
        public void CreateChallenge()
        {
            _key = new byte[32];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                random.GetBytes(_key);
            }

            _code = EmailVerification.GenerateCode();
            DateTime created = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Guid context = Guid.NewGuid();
            _challenge = new VerificationCode
            {
                TargetEmail = Email,
                Purpose = RegistrationController.VerificationPurpose,
                VerificationContext = context,
                CodeHash = EmailVerification.ProtectCode(
                    _key,
                    new VerificationTarget(
                        Email, RegistrationController.VerificationPurpose, context),
                    _code),
                CreatedAt = created,
                ExpiresAt = created.AddMinutes(2),
                ResendAfter = created.AddMinutes(2)
            };
        }

        [Test]
        public void GenerateCode_ProducesSixAsciiDigitsIncludingLeadingZero()
        {
            // Arrange
            string GenerateCode(int index)
            {
                return EmailVerification.GenerateCode();
            }

            // Act
            string[] codes = Enumerable.Range(0, 512)
                .Select(GenerateCode)
                .ToArray();

            bool IsValidCode(string code)
            {
                return code.Length == 6
                    && code.All(IsDigit);
            }

            bool IsDigit(char digit)
            {
                return digit >= '0' && digit <= '9';
            }

            // Assert
            Assert.That(codes.All(IsValidCode)
                && codes.Any(code => code[0] == '0'), Is.True);
        }

        [Test]
        public void CheckCode_CorrectCode_AcceptsVerification()
        {
            // Arrange
            string validCode = _code;

            // Act
            RegistrationIssue? actual = EmailVerification.CheckCode(_challenge, _key, validCode);

            // Assert
            Assert.That(actual, Is.Null);
        }

        [TestCase(0, RegistrationIssue.VerificationIncorrect)]
        [TestCase(1, RegistrationIssue.VerificationIncorrect)]
        [TestCase(2, RegistrationIssue.VerificationAttemptsExhausted)]
        public void CheckCode_WrongCode_RecordsAttempt(int priorAttempts, RegistrationIssue issue)
        {
            // Arrange
            _challenge.AttemptCount = priorAttempts;
            char changedDigit = _code[0] == '0' ? '1' : '0';
            string incorrectCode = changedDigit + _code.Substring(1);

            // Act
            RegistrationIssue? actual = EmailVerification.CheckCode(
                _challenge, _key, incorrectCode);

            // Assert
            Assert.That((actual, _challenge.AttemptCount),
                Is.EqualTo(((RegistrationIssue?)issue, priorAttempts + 1)));
        }

        [Test]
        public void CheckState_ExhaustedChallenge_RejectsFurtherVerification()
        {
            // Arrange
            _challenge.AttemptCount = 3;

            // Act
            RegistrationIssue? actual = CheckAt(_challenge.CreatedAt);

            // Assert
            Assert.That(actual,
                Is.EqualTo(RegistrationIssue.VerificationAttemptsExhausted));
        }

        [TestCase(-1, null)]
        [TestCase(0, RegistrationIssue.VerificationExpired)]
        [TestCase(1, RegistrationIssue.VerificationExpired)]
        public void CheckState_AtExpirationBoundary_EnforcesValidity(
            long ticks, RegistrationIssue? issue)
        {
            // Arrange
            DateTime now = _challenge.ExpiresAt.AddTicks(ticks);

            // Act
            RegistrationIssue? actual = CheckAt(now);

            // Assert
            Assert.That(actual, Is.EqualTo(issue));
        }

        [TestCase(-1, false)]
        [TestCase(0, true)]
        [TestCase(1, true)]
        public void CanSend_AtResendBoundary_EnforcesCooldown(long ticks, bool expected)
        {
            // Arrange
            DateTime now = _challenge.ResendAfter.Value.AddTicks(ticks);

            // Act
            bool actual = EmailVerification.CanSend(_challenge, now);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("email")]
        [TestCase("purpose")]
        [TestCase("context")]
        public void CheckState_ChallengeBelongsToAnotherAttempt_RejectsVerification(string mismatch)
        {
            // Arrange
            string email = mismatch == "email" ? "different@example.invalid" : Email;
            string purpose = mismatch == "purpose"
                ? "Other" : RegistrationController.VerificationPurpose;
            Guid context = mismatch == "context"
                ? Guid.NewGuid() : _challenge.VerificationContext.Value;

            // Act
            RegistrationIssue? issue = EmailVerification.CheckState(
                _challenge, new VerificationTarget(email, purpose, context), _challenge.CreatedAt);

            // Assert
            Assert.That(issue, Is.EqualTo(RegistrationIssue.VerificationRequired));
        }

        [Test]
        public void CheckState_UsedCode_RejectsVerification()
        {
            // Arrange
            _challenge.IsUsed = true;

            // Act
            RegistrationIssue? actual = CheckAt(_challenge.CreatedAt);

            // Assert
            Assert.That(actual,
                Is.EqualTo(RegistrationIssue.VerificationUnavailable));
        }

        [Test]
        public void Activate_ReplacesPreviousChallengeAndRestartsLifetime()
        {
            // Arrange
            Guid previousContext = _challenge.VerificationContext.Value;
            Guid nextContext = Guid.NewGuid();
            DateTime issuedAt = _challenge.ExpiresAt;
            string replacement = EmailVerification.GenerateReplacementCode(_challenge, _key);
            VerificationTarget next = new VerificationTarget(
                Email, _challenge.Purpose, nextContext);
            string verifier = EmailVerification.ProtectCode(_key, next, replacement);

            // Act
            EmailVerification.Activate(_challenge, next, verifier, issuedAt);

            RegistrationIssue? oldContext = EmailVerification.CheckState(
                _challenge,
                new VerificationTarget(Email, _challenge.Purpose, previousContext),
                issuedAt);
            RegistrationIssue? oldDigits = EmailVerification.CheckCode(_challenge, _key, _code);

            // Assert
            Assert.That((oldContext, oldDigits, _challenge.ExpiresAt), Is.EqualTo(
                ((RegistrationIssue?)RegistrationIssue.VerificationRequired,
                 (RegistrationIssue?)RegistrationIssue.VerificationIncorrect,
                     issuedAt.AddMinutes(2))));
        }

        private RegistrationIssue? CheckAt(DateTime now)
        {
            VerificationTarget target = new VerificationTarget(
                Email,
                RegistrationController.VerificationPurpose,
                _challenge.VerificationContext.Value);
            return EmailVerification.CheckState(_challenge, target, now);
        }
    }
}
