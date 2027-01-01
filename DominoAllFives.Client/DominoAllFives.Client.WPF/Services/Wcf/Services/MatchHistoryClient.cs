using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>Requests account history through a short-lived WCF proxy.</summary>
    public sealed class MatchHistoryClient : IMatchHistoryClient
    {
        private const string EndpointName = "MatchHistoryEndpoint";

        /// <inheritdoc/>
        public MatchHistory GetMatchHistory(string sessionKey, int beforeMatchId)
        {
            MatchHistory InvokeGetMatchHistory(MatchHistoryServiceClient proxy)
            {
                return proxy.GetMatchHistory(sessionKey, beforeMatchId);
            }

            return WcfInvoker.Invoke<MatchHistoryServiceClient, MatchHistory>(
                CreateProxy, InvokeGetMatchHistory);
        }

        private static MatchHistoryServiceClient CreateProxy()
        {
            return new MatchHistoryServiceClient(EndpointName);
        }
    }
}
