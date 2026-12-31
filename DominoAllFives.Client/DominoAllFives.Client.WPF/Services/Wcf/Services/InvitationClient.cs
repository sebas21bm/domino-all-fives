using System;
using System.Collections.Generic;

using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>
    /// Invokes lobby invitation operations through the configured WCF endpoint.
    /// </summary>
    public sealed class InvitationClient : IInvitationClient
    {
        private const string EndpointName = "InvitationEndpoint";
        private static readonly TimeSpan emailSendTimeout = TimeSpan.FromSeconds(25);

        /// <inheritdoc/>
        public List<InvitableFriend> GetInvitableFriends(string sessionKey)
        {
            List<InvitableFriend> RetrieveFriends(InvitationServiceClient proxy)
            {
                return proxy.GetInvitableFriends(sessionKey);
            }

            List<InvitableFriend> result = WcfInvoker.Invoke<InvitationServiceClient, List<InvitableFriend>>(
                CreateProxy,
                RetrieveFriends);
            return result ?? new List<InvitableFriend>();
        }

        /// <inheritdoc/>
        public bool SendLobbyInvitation(string sessionKey, int targetPlayerId)
        {
            bool SendInvitation(InvitationServiceClient proxy)
            {
                proxy.InnerChannel.OperationTimeout = emailSendTimeout;
                return proxy.SendLobbyInvitation(sessionKey, targetPlayerId);
            }

            return WcfInvoker.Invoke<InvitationServiceClient, bool>(
                CreateProxy,
                SendInvitation);
        }

        /// <inheritdoc/>
        public List<LobbyInvitation> GetPendingLobbyInvitations(string sessionKey)
        {
            List<LobbyInvitation> RetrieveInvitations(InvitationServiceClient proxy)
            {
                return proxy.GetPendingLobbyInvitations(sessionKey);
            }

            List<LobbyInvitation> result = WcfInvoker.Invoke<InvitationServiceClient, List<LobbyInvitation>>(
                CreateProxy,
                RetrieveInvitations);
            return result ?? new List<LobbyInvitation>();
        }

        private static InvitationServiceClient CreateProxy()
        {
            return new InvitationServiceClient(EndpointName);
        }
    }
}