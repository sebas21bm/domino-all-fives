using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using NUnit.Framework;

namespace DominoAllFives.Server.Tests
{
    [TestFixture]
    public class AccountAccessStatusTests
    {
        [TestCase(true, true, LoginStatus.InvalidCredentials)]
        [TestCase(true, false, LoginStatus.InvalidCredentials)]
        [TestCase(false, true, LoginStatus.Banned)]
        [TestCase(false, false, LoginStatus.None)]
        public void EnsureCanLogin_StoredFlags_ReturnsExpectedStatus(
            bool isDeleted,
            bool isBanned,
            LoginStatus expectedStatus)
        {
            // Arrange
            AccountAccessStatus status = AccountAccessStatus.FromStoredState(
                isDeleted,
                isBanned);
            // Act
            LoginStatus result = status.EnsureCanLogin();
            // Assert
            Assert.That(result, Is.EqualTo(expectedStatus));
        }
    }
}
