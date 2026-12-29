using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>
    /// Invokes session operations using client types generated from the server metadata.
    /// </summary>
    public sealed class SessionClient : ISessionClient
    {
        public PlayerAccount LoginWithAccount(Credentials credentials)
        {
            return WcfInvoker.Invoke<SessionAccountClient, PlayerAccount>(
                () => new SessionAccountClient(
                "AuthenticationEndpoint"),
                proxy => proxy.LoginWithAccount(credentials));
        }

        public GuestSession LoginAsGuest()
        {
            return WcfInvoker.Invoke<SessionAccountClient, GuestSession>(
                () => new SessionAccountClient("AuthenticationEndpoint"),
                proxy => proxy.LoginAsGuest());
        }

        public void RenewSession(string sessionKey)
        {
            WcfInvoker.Invoke(
                () => new SessionAccountClient("AuthenticationEndpoint"),
                proxy => proxy.RenewSession(sessionKey));
        }

        public void Logout(string sessionKey)
        {
            WcfInvoker.Invoke(
                () => new SessionAccountClient("AuthenticationEndpoint"),
                proxy => proxy.Logout(sessionKey));
        }
    }
}
