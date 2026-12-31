using System;
using System.ServiceModel;

namespace DominoAllFives.Client.WPF.Services.Wcf
{
    /// <summary>
    /// Releases each generated proxy after the call, aborting a faulted connection.
    /// </summary>
    internal static class WcfInvoker
    {
        /// <summary>
        /// Executes an operation without a result and releases its proxy.
        /// </summary>
        public static void Invoke<TProxy>(
            Func<TProxy> createProxy,
            Action<TProxy> operation)
            where TProxy : ICommunicationObject
        {
            TProxy proxy = createProxy();
            bool completed = false;

            try
            {
                operation(proxy);
                completed = true;
            }
            finally
            {
                if (completed)
                {
                    WcfChannelCleanup.Close(proxy);
                }
                else
                {
                    WcfChannelCleanup.Abort(proxy);
                }
            }
        }

        /// <summary>
        /// Executes an operation with a result using the same proxy lifecycle.
        /// </summary>
        public static TResult Invoke<TProxy, TResult>(
            Func<TProxy> createProxy,
            Func<TProxy, TResult> operation)
            where TProxy : ICommunicationObject
        {
            TResult result = default;

            void ExecuteOperation(TProxy proxy)
            {
                result = operation(proxy);
            }

            Invoke<TProxy>(createProxy, ExecuteOperation);
            return result;
        }
    }
}