using System.Collections.Generic;
using DominoAllFives.BusinessLogic.Gameplay;
using GameplayContracts = DominoAllFives.Contracts.Gameplay;

namespace DominoAllFives.BusinessLogic.Controllers
{
    public sealed class MatchUpdate
    {
        public GameplayContracts.MatchView View { get; internal set; }
        public IReadOnlyList<GameplayContracts.PlayerHand> Hands { get; internal set; }
        public GameplayContracts.RoundResult Round { get; internal set; }
        public GameplayContracts.MatchResult Result { get; internal set; }
        public bool HasStateChange { get; internal set; }
        public MatchUpdateQueue PendingUpdates { get; internal set; }
        internal ActiveMatch FinishedMatch { get; set; }

        /// <summary>Persists the terminal snapshot outside the match manager lock.</summary>
        public void SaveResult()
        {
            if (FinishedMatch?.History == null || Result == null)
            {
                return;
            }
            Result.SaveStatus = Result.Phase == GameplayContracts.MatchStatus.Cancelled
                ? GameplayContracts.MatchSaveStatus.NotApplicable
                    : GameplayContracts.MatchSaveStatus.Unconfirmed;
            try
            {
                Result.SaveStatus = FinishedMatch.History.Finish(
                    Result, FinishedMatch.FinishedAt.Value);
            }
            finally
            {
                FinishedMatch.SaveStatus = Result.SaveStatus;
            }
        }
    }
}
