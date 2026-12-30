using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>Requests account history through a short-lived WCF proxy.</summary>
    public sealed class MatchHistoryClient : IMatchHistoryClient
    {
        /// <inheritdoc/>
        public MatchHistory GetMatchHistory(string sessionKey, int beforeMatchId)
        {
            return WcfInvoker.Invoke<MatchHistoryServiceClient, MatchHistory>(
                () => new MatchHistoryServiceClient("MatchHistoryEndpoint"),
                proxy => proxy.GetMatchHistory(sessionKey, beforeMatchId));
        }
    }
}
