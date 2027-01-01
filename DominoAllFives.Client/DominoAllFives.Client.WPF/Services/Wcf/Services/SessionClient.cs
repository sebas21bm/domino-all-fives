using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>
    /// Invokes session operations using client types generated from the server metadata.
    /// </summary>
    public sealed class SessionClient : ISessionClient
    {
        private const string EndpointName = "AuthenticationEndpoint";

        public PlayerAccount LoginWithAccount(Credentials credentials)
        {
            PlayerAccount InvokeLoginWithAccount(SessionAccountClient proxy)
            {
                return proxy.LoginWithAccount(credentials);
            }

            return WcfInvoker.Invoke<SessionAccountClient, PlayerAccount>(
                CreateProxy, InvokeLoginWithAccount);
        }

        public GuestSession LoginAsGuest()
        {
            GuestSession InvokeLoginAsGuest(SessionAccountClient proxy)
            {
                return proxy.LoginAsGuest();
            }

            return WcfInvoker.Invoke<SessionAccountClient, GuestSession>(
                CreateProxy, InvokeLoginAsGuest);
        }

        public void RenewSession(string sessionKey)
        {
            void InvokeRenewSession(SessionAccountClient proxy)
            {
                proxy.RenewSession(sessionKey);
            }

            WcfInvoker.Invoke<SessionAccountClient>(
                CreateProxy, InvokeRenewSession);
        }

        public void Logout(string sessionKey)
        {
            void InvokeLogout(SessionAccountClient proxy)
            {
                proxy.Logout(sessionKey);
            }

            WcfInvoker.Invoke<SessionAccountClient>(
                CreateProxy, InvokeLogout);
        }

        private static SessionAccountClient CreateProxy()
        {
            return new SessionAccountClient(EndpointName);
        }
    }
}
