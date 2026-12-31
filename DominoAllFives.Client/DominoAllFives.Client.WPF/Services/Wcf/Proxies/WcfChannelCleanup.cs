using System;
using System.ServiceModel;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.Services.Wcf
{
    internal static class WcfChannelCleanup
    {
        internal static void Close<TProxy>(TProxy proxy) where TProxy : ICommunicationObject
        {
            try
            {
                switch (proxy.State)
                {
                    case CommunicationState.Closed:
                        return;
                    case CommunicationState.Faulted:
                        Abort(proxy);
                        return;
                    default:
                        proxy.Close();
                        return;
                }
            }
            catch (CommunicationException error)
            {
                HandleCloseFailure(proxy, error);
            }
            catch (TimeoutException error)
            {
                HandleCloseFailure(proxy, error);
            }
            catch (InvalidOperationException error)
            {
                HandleCloseFailure(proxy, error);
            }
        }

        internal static void Abort<TProxy>(TProxy proxy) where TProxy : ICommunicationObject
        {
            try
            {
                proxy.Abort();
            }
            catch (CommunicationException error)
            {
                LogAbortFailure<TProxy>(error);
            }
            catch (TimeoutException error)
            {
                LogAbortFailure<TProxy>(error);
            }
            catch (InvalidOperationException error)
            {
                LogAbortFailure<TProxy>(error);
            }
        }

        private static void HandleCloseFailure<TProxy>(TProxy proxy, Exception error)
            where TProxy : ICommunicationObject
        {
            LoggerFactoryProvider.CreateLogger<TProxy>().LogWarning(
                error, "The WCF channel could not be closed cleanly.");
            Abort(proxy);
        }

        private static void LogAbortFailure<TProxy>(Exception error)
        {
            LoggerFactoryProvider.CreateLogger<TProxy>().LogWarning(
                error, "The WCF channel could not be aborted.");
        }
    }
}
