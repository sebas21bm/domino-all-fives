using System;
using System.ServiceModel;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using NUnit.Framework;
using Proxy = global::DominoAllFivesService;

namespace DominoAllFives.Server.AdditionalTest
{
    [TestFixture]
    public class SessionServiceTests
    {
        [Test]
        public void LoginWithAccount_NullCredentials_ReturnsInvalidCredentialsFault()
        {
            // Arrange
            DominoService service = new DominoService();
            // Act
            TestDelegate login = () => service.LoginWithAccount(null);
            // Assert
            Assert.That(
                login,
                Throws.TypeOf<FaultException<AccountIssue>>()
                    .With.Property("Detail").EqualTo(AccountIssue.InvalidCredentials));
        }

        [Test]
        public void LoginWithAccount_MissingPassword_ReturnsInvalidCredentialsFault()
        {
            // Arrange
            DominoService service = new DominoService();
            Credentials credentials = Credentials.ForLogin("player", null);
            // Act
            TestDelegate login = () => service.LoginWithAccount(credentials);
            // Assert
            Assert.That(
                login,
                Throws.TypeOf<FaultException<AccountIssue>>()
                    .With.Property("Detail").EqualTo(AccountIssue.InvalidCredentials));
        }

        [Test]
        public void Logout_GuestThroughGeneratedProxy_EndsSessionAndReturnsTypedRenewalFault()
        {
            Uri address = new Uri("net.pipe://localhost/session-test/" + Guid.NewGuid().ToString("N"));
            NetNamedPipeBinding binding = new NetNamedPipeBinding(NetNamedPipeSecurityMode.None);
            ServiceHost host = new ServiceHost(typeof(DominoService), address);
            host.AddServiceEndpoint(typeof(ISessionService), binding, string.Empty);
            Proxy.SessionAccountClient client = new Proxy.SessionAccountClient(binding, new EndpointAddress(address));
            string key = null;
            try
            {
                host.Open();
                Proxy.GuestSession guest = client.LoginAsGuest();
                key = guest.SessionKey;
                client.RenewSession(key);
                client.Logout(key);

                Proxy.AccountIssue? rejected = ReadRenewalIssue(client, key);

                bool guestNameAssigned = guest.Username.StartsWith("GUEST_", StringComparison.Ordinal);
                Assert.That((guest.GuestId != Guid.Empty, guestNameAssigned, guest.ParticipationId < 0,
                    rejected, SessionManager.IsActive(key)),
                    Is.EqualTo((true, true, true, (Proxy.AccountIssue?)Proxy.AccountIssue.InvalidSession, false)));
            }
            finally
            {
                client.Abort();
                host.Abort();
                if (key != null)
                {
                    SessionManager.RemoveSession(key);
                }
            }
        }

        [Test]
        public void GetMyProfile_GuestSession_ReturnsRegisteredAccountRequired()
        {
            DominoService service = new DominoService();
            GuestSession guest = service.LoginAsGuest();
            try
            {
                Assert.That(() => service.GetMyProfile(guest.SessionKey),
                    Throws.TypeOf<FaultException<AccessIssue>>().With.Property("Detail")
                        .EqualTo(AccessIssue.RegisteredAccountRequired));
            }
            finally
            {
                service.Logout(guest.SessionKey);
            }
        }

        private static Proxy.AccountIssue? ReadRenewalIssue(Proxy.SessionAccountClient client, string key)
        {
            try
            {
                client.RenewSession(key);
                return null;
            }
            catch (FaultException<Proxy.AccountIssue> exception)
            {
                return exception.Detail;
            }
        }
    }
}
