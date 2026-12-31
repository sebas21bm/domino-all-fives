using System;
using System.ServiceModel;
using System.Threading;

namespace DominoAllFives.Client.WPF.Services.Wcf
{
    /// <summary>Tracks one duplex session independently of the event sender.</summary>
    internal sealed class DuplexChannel<TProxy> where TProxy : class, ICommunicationObject
    {
        private readonly Action _onDisconnect;
        private int _ended;
        private int _released;
        private volatile bool _opened;

        internal TProxy Proxy { get; }

        internal bool IsActive
        {
            get { return Volatile.Read(ref _ended) == 0; }
        }

        internal DuplexChannel(TProxy proxy, Action onDisconnect)
        {
            Proxy = proxy;
            _onDisconnect = onDisconnect;
            Proxy.Faulted += OnEnded;
            Proxy.Closed += OnEnded;
        }

        internal void Open(Action<TProxy> startSession)
        {
            bool completed = false;
            try
            {
                if (!IsActive)
                {
                    throw new CommunicationException("The duplex channel has ended.");
                }

                startSession(Proxy);
                if (!IsActive || Proxy.State != CommunicationState.Opened)
                {
                    throw new CommunicationException("The duplex channel is unavailable.");
                }

                _opened = true;
                completed = true;
            }
            finally
            {
                if (!completed)
                {
                    Release();
                }
            }
        }

        internal void Release()
        {
            Interlocked.Exchange(ref _ended, 1);
            if (Interlocked.Exchange(ref _released, 1) != 0)
            {
                return;
            }

            Proxy.Faulted -= OnEnded;
            Proxy.Closed -= OnEnded;
            if (_opened)
            {
                WcfChannelCleanup.Close(Proxy);
            }
            else
            {
                WcfChannelCleanup.Abort(Proxy);
            }
        }

        private void OnEnded(object sender, EventArgs args)
        {
            if (Interlocked.Exchange(ref _ended, 1) == 0)
            {
                _onDisconnect();
            }
        }
    }
}
