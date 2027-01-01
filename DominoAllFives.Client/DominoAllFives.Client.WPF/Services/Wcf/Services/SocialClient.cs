using System;
using System.Collections.Generic;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    internal enum SocialAction
    {
        Send,
        Accept,
        Reject,
        Cancel,
        Remove
    }

    internal sealed class SocialClient : IPlayerProfileClient
    {
        private const string EndpointName = "SocialEndpoint";

        public List<SocialPlayer> SearchPlayers(string sessionKey, string username)
        {
            List<SocialPlayer> InvokeSearchPlayers(SocialServiceClient proxy)
            {
                return proxy.SearchPlayers(sessionKey, username);
            }

            return WcfInvoker.Invoke<SocialServiceClient, List<SocialPlayer>>(
                CreateRequestProxy, InvokeSearchPlayers);
        }

        public PlayerProfile GetPublicProfile(string sessionKey, int playerId)
        {
            PlayerProfile InvokeGetPublicProfile(SocialServiceClient proxy)
            {
                return proxy.GetPublicProfile(sessionKey, playerId);
            }

            return WcfInvoker.Invoke<SocialServiceClient, PlayerProfile>(
                CreateRequestProxy, InvokeGetPublicProfile);
        }

        public SocialOutcome Apply(string sessionKey, SocialAction action, int id)
        {
            SocialOutcome InvokeSendFriendRequest(SocialServiceClient proxy)
            {
                return proxy.SendFriendRequest(sessionKey, id);
            }

            SocialOutcome InvokeAcceptFriendRequest(SocialServiceClient proxy)
            {
                return proxy.AcceptFriendRequest(sessionKey, id);
            }

            SocialOutcome InvokeRejectFriendRequest(SocialServiceClient proxy)
            {
                return proxy.RejectFriendRequest(sessionKey, id);
            }

            SocialOutcome InvokeCancelFriendRequest(SocialServiceClient proxy)
            {
                return proxy.CancelFriendRequest(sessionKey, id);
            }

            SocialOutcome InvokeRemoveFriend(SocialServiceClient proxy)
            {
                return proxy.RemoveFriend(sessionKey, id);
            }

            switch (action)
            {
                case SocialAction.Send:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        CreateRequestProxy, InvokeSendFriendRequest);
                case SocialAction.Accept:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        CreateRequestProxy, InvokeAcceptFriendRequest);
                case SocialAction.Reject:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        CreateRequestProxy, InvokeRejectFriendRequest);
                case SocialAction.Cancel:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        CreateRequestProxy, InvokeCancelFriendRequest);
                case SocialAction.Remove:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        CreateRequestProxy, InvokeRemoveFriend);
                default:
                    throw new ArgumentOutOfRangeException(nameof(action));
            }
        }

        internal static SocialServiceClient CreateProxy(SocialCallbackHandler callback)
        {
            return new SocialServiceClient(new InstanceContext(callback), EndpointName);
        }

        internal SocialSnapshot GetSnapshot(string sessionKey)
        {
            SocialSnapshot InvokeGetSocialSnapshot(SocialServiceClient proxy)
            {
                return proxy.GetSocialSnapshot(sessionKey);
            }

            return WcfInvoker.Invoke<SocialServiceClient, SocialSnapshot>(
                CreateRequestProxy, InvokeGetSocialSnapshot);
        }

        private static SocialServiceClient CreateRequestProxy()
        {
            return CreateProxy(new SocialCallbackHandler());
        }
    }
}
