using System.Collections.Generic;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>
    /// Retrieves ranking through the configured remote endpoint.
    /// </summary>
    public sealed class RankingClient : IRankingClient
    {
        private const string EndpointName = "RankingEndpoint";

        public List<RankingEntry> GetTopWinsRanking()
        {
            List<RankingEntry> InvokeGetTopWinsRanking(RankingRemoteServiceClient proxy)
            {
                return proxy.GetTopWinsRanking();
            }

            return WcfInvoker.Invoke<RankingRemoteServiceClient, List<RankingEntry>>(
                CreateProxy, InvokeGetTopWinsRanking);
        }

        public int GetWinsRankingPositionById(int playerId)
        {
            int InvokeGetWinsRankingPositionById(RankingRemoteServiceClient proxy)
            {
                return proxy.GetWinsRankingPositionById(playerId);
            }

            return WcfInvoker.Invoke<RankingRemoteServiceClient, int>(
                CreateProxy, InvokeGetWinsRankingPositionById);
        }

        private static RankingRemoteServiceClient CreateProxy()
        {
            return new RankingRemoteServiceClient(EndpointName);
        }
    }
}
