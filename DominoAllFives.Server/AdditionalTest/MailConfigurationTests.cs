using System;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.AdditionalTest
{
    [TestFixture]
    public sealed class MailConfigurationTests
    {
        private const string ValidUsername = "player";
        private const string ValidEmail = "player@gmail.com";
        private const string ValidPassword = "StrongPass1!";
        private const string PreferredLanguage = "es-MX";

        [Test]
        [NonParallelizable]
        public void SendRegistrationCode_MissingSmtpConfiguration_ReturnsMailUnavailable()
        {
            // Arrange
            const string SenderVariable = "DOMINO_GMAIL_ADDRESS";
            const string PasswordVariable = "DOMINO_GMAIL_APP_PASSWORD";
            string originalSender = Environment.GetEnvironmentVariable(SenderVariable);
            string originalPassword = Environment.GetEnvironmentVariable(PasswordVariable);
            RegistrationController controller = new RegistrationController();
            AccountRegistration registration = AccountRegistration.Create(
                ValidUsername, ValidEmail, ValidPassword, PreferredLanguage);

            try
            {
                Environment.SetEnvironmentVariable(SenderVariable, "unconfigured");
                Environment.SetEnvironmentVariable(PasswordVariable, null);

                void SendCode()
                {
                    controller.SendRegistrationCode(registration, Guid.NewGuid());
                }

                // Act
                TestDelegate send = SendCode;

                // Assert
                Assert.That(send, Throws.TypeOf<RegistrationRuleException>()
                    .With.Property("Issue").EqualTo(RegistrationIssue.VerificationMailUnavailable));
            }
            finally
            {
                Environment.SetEnvironmentVariable(SenderVariable, originalSender);
                Environment.SetEnvironmentVariable(PasswordVariable, originalPassword);
            }
        }
    }
}
