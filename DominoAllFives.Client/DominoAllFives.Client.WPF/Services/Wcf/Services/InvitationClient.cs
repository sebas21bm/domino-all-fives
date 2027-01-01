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

        /// <inheritdoc/>
        public List<InvitableFriend> GetInvitableFriends(string sessionKey)
        {
            List<InvitableFriend> RetrieveFriends(InvitationServiceClient proxy)
            {
                return proxy.GetInvitableFriends(sessionKey);
            }

            return WcfInvoker.Invoke<InvitationServiceClient, List<InvitableFriend>>(
                CreateProxy, RetrieveFriends)
                ?? throw new InvalidOperationException();
        }

        /// <inheritdoc/>
        public bool SendLobbyInvitation(string sessionKey, int targetPlayerId)
        {
            bool SendInvitation(InvitationServiceClient proxy)
            {
                proxy.InnerChannel.OperationTimeout = WcfOperationTimeouts.emailDelivery;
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

            return WcfInvoker.Invoke<InvitationServiceClient, List<LobbyInvitation>>(
                CreateProxy, RetrieveInvitations)
                ?? throw new InvalidOperationException();
        }

        private static InvitationServiceClient CreateProxy()
        {
            return new InvitationServiceClient(EndpointName);
        }
    }
}