using System;
using System.Threading;

namespace DominoAllFives.Client.WPF.Services.Wcf
{
    /// <summary>Serializes proxy access without holding the monitor during WCF calls.</summary>
    internal sealed class LobbyOperations
    {
        private readonly object _stateLock = new object();
        private Thread _owner;

        internal IDisposable Enter()
        {
            lock (_stateLock)
            {
                if (_owner == Thread.CurrentThread)
                {
                    throw new InvalidOperationException("A lobby operation is already running.");
                }

                while (_owner != null)
                {
                    Monitor.Wait(_stateLock);
                }

                _owner = Thread.CurrentThread;
                return new Operation(this);
            }
        }

        private void Exit()
        {
            lock (_stateLock)
            {
                _owner = null;
                Monitor.PulseAll(_stateLock);
            }
        }

        private sealed class Operation : IDisposable
        {
            private LobbyOperations _operations;

            internal Operation(LobbyOperations operations)
            {
                _operations = operations;
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref _operations, null)?.Exit();
            }
        }
    }
}
