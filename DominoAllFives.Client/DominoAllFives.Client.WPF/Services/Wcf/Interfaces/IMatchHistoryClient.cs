using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Interfaces
{
    /// <summary>Retrieves completed matches for the current account.</summary>
    public interface IMatchHistoryClient
    {
        /// <summary>Returns the history associated with the supplied session.</summary>
        MatchHistory GetMatchHistory(string sessionKey, int beforeMatchId);
    }
}
