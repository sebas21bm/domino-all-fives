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

        internal SocialSnapshot GetSnapshot(string sessionKey)
        {
            return WcfInvoker.Invoke<SocialServiceClient, SocialSnapshot>(
                () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                proxy => proxy.GetSocialSnapshot(sessionKey));
        }

        public List<SocialPlayer> SearchPlayers(string sessionKey, string username)
        {
            return WcfInvoker.Invoke<SocialServiceClient, List<SocialPlayer>>(
                () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                proxy => proxy.SearchPlayers(sessionKey, username));
        }

        public PlayerProfile GetPublicProfile(string sessionKey, int playerId)
        {
            return WcfInvoker.Invoke<SocialServiceClient, PlayerProfile>(
                () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                proxy => proxy.GetPublicProfile(sessionKey, playerId));
        }

        public SocialOutcome Apply(string sessionKey, SocialAction action, int id)
        {
            switch (action)
            {
                case SocialAction.Send:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                        proxy => proxy.SendFriendRequest(sessionKey, id));
                case SocialAction.Accept:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                        proxy => proxy.AcceptFriendRequest(sessionKey, id));
                case SocialAction.Reject:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                        proxy => proxy.RejectFriendRequest(sessionKey, id));
                case SocialAction.Cancel:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                        proxy => proxy.CancelFriendRequest(sessionKey, id));
                case SocialAction.Remove:
                    return WcfInvoker.Invoke<SocialServiceClient, SocialOutcome>(
                        () => new SocialServiceClient(new InstanceContext(new SocialCallbackHandler()), EndpointName),
                        proxy => proxy.RemoveFriend(sessionKey, id));
                default:
                    throw new ArgumentOutOfRangeException(nameof(action));
            }
        }

        internal static SocialServiceClient CreateProxy(SocialCallbackHandler callback)
        {
            return new SocialServiceClient(new InstanceContext(callback), EndpointName);
        }
    }
}
