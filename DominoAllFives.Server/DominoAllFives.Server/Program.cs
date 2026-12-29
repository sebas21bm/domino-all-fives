using System;
using System.Collections.Generic;
using System.ServiceModel;

using DominoAllFives.Server.Logging;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Server
{
    internal sealed class Program
    {
        private static readonly ILogger<Program> logger =
            LoggerFactoryProvider.CreateLogger<Program>();

        private Program()
        {
        }

        private static int Main()
        {
            Type[] serviceTypes =
            {
                typeof(DominoService),
                typeof(LobbyService),
                typeof(MatchService),
                typeof(ChatService)
            };

            List<ServiceHost> hosts = new List<ServiceHost>(serviceTypes.Length);
            try
            {
                foreach (Type serviceType in serviceTypes)
                {
                    ServiceHost host = new ServiceHost(serviceType);
                    hosts.Add(host);
                    host.Open();
                }

                logger.LogInformation("Domino All Fives server is running.");
                Console.WriteLine("Press Enter to stop the server.");
                Console.ReadLine();
            }
            finally
            {
                for (int index = hosts.Count - 1; index >= 0; index--)
                {
                    CloseHost(hosts[index]);
                }
            }

            return 0;
        }

        private static void CloseHost(ServiceHost host)
        {
            if (host.State == CommunicationState.Closed)
            {
                return;
            }

            if (host.State == CommunicationState.Faulted)
            {
                logger.LogDebug(
                    "WCF service host {ServiceName} was already faulted and will be aborted.",
                    host.Description.Name);
                host.Abort();
                return;
            }

            try
            {
                host.Close();
            }
            catch (CommunicationException ex)
            {
                logger.LogWarning(
                    ex,
                    "WCF service host {ServiceName} could not close normally and will be aborted.",
                    host.Description.Name);
                host.Abort();
            }
            catch (TimeoutException ex)
            {
                logger.LogWarning(
                    ex,
                    "WCF service host {ServiceName} close timed out and will be aborted.",
                    host.Description.Name);
                host.Abort();
            }
        }
    }
}