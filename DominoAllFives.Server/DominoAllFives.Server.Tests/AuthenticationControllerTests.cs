using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public class AuthenticationControllerTests
    {
        [Test]
        public void LoginWithAccount_NullCredentials_ThrowsInvalidCredentials()
        {
            // Arrange
            AuthenticationController controller = new AuthenticationController();

            void LoginWithoutCredentials()
            {
                controller.LoginWithAccount(null);
            }

            // Act
            TestDelegate login = LoginWithoutCredentials;
            // Assert
            Assert.That(
                login,
                Throws.TypeOf<AccountRuleException>()
                    .With.Property("Issue").EqualTo(AccountIssue.InvalidCredentials));
        }

        [Test]
        public void LoginWithAccount_MissingPassword_ThrowsInvalidCredentials()
        {
            // Arrange
            AuthenticationController controller = new AuthenticationController();
            Credentials credentials = Credentials.ForLogin("player", null);

            void Login()
            {
                controller.LoginWithAccount(credentials);
            }

            // Act
            TestDelegate login = Login;
            // Assert
            Assert.That(
                login,
                Throws.TypeOf<AccountRuleException>()
                    .With.Property("Issue").EqualTo(AccountIssue.InvalidCredentials));
        }
    }
}
