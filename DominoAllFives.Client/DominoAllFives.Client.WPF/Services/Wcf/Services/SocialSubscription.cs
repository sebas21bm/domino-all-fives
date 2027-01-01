using System;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    internal sealed class SocialSubscription
    {
        private readonly object _stateLock = new object();
        private SocialServiceClient _proxy;
        private SocialCallbackHandler _callback;
        private bool _opened;
        private bool _stopped;

        internal event Action<SocialSubscription> Changed;
        internal event Action<SocialSubscription> Disconnected;

        internal bool Open(string sessionKey)
        {
            SocialCallbackHandler callback = new SocialCallbackHandler();
            SocialServiceClient proxy = SocialClient.CreateProxy(callback);
            ICommunicationObject channel = proxy;
            callback.Changed += PublishChange;
            channel.Closed += PublishDisconnection;
            channel.Faulted += PublishDisconnection;

            bool registered = false;
            bool opened = false;
            try
            {
                lock (_stateLock)
                {
                    if (_stopped || _proxy != null)
                    {
                        return false;
                    }

                    _proxy = proxy;
                    _callback = callback;
                    registered = true;
                }

                proxy.OpenSocialSession(sessionKey);
                bool channelOpen = proxy.State == CommunicationState.Opened;
                lock (_stateLock)
                {
                    opened = channelOpen && !_stopped && ReferenceEquals(_proxy, proxy);
                    _opened = opened;
                }

                return opened;
            }
            finally
            {
                if (!opened)
                {
                    AbortFailedConnection(proxy, callback, registered);
                }
            }
        }

        internal void RequestStop()
        {
            lock (_stateLock)
            {
                _stopped = true;
            }
        }

        internal void Close()
        {
            SocialServiceClient proxy;
            SocialCallbackHandler callback;
            bool opened;
            lock (_stateLock)
            {
                _stopped = true;
                proxy = _proxy;
                callback = _callback;
                opened = _opened;
                _proxy = null;
                _callback = null;
            }

            if (proxy != null)
            {
                Detach(proxy, callback);
                if (opened)
                {
                    WcfChannelCleanup.Close(proxy);
                }
                else
                {
                    WcfChannelCleanup.Abort(proxy);
                }
            }
        }

        private void AbortFailedConnection(
            SocialServiceClient proxy, SocialCallbackHandler callback, bool registered)
        {
            if (registered)
            {
                lock (_stateLock)
                {
                    if (!ReferenceEquals(_proxy, proxy))
                    {
                        return;
                    }

                    _proxy = null;
                    _callback = null;
                }
            }

            Detach(proxy, callback);
            WcfChannelCleanup.Abort(proxy);
        }

        private void Detach(SocialServiceClient proxy, SocialCallbackHandler callback)
        {
            ICommunicationObject channel = proxy;
            callback.Changed -= PublishChange;
            channel.Closed -= PublishDisconnection;
            channel.Faulted -= PublishDisconnection;
        }

        private void PublishChange()
        {
            Changed?.Invoke(this);
        }

        private void PublishDisconnection(object sender, EventArgs eventArgs)
        {
            Disconnected?.Invoke(this);
        }
    }
}
