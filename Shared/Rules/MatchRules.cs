namespace DominoAllFives.Rules
{
    /// <summary>Player counts and score targets used by the lobby and game.</summary>
    public static class MatchRules
    {
        public const int MinimumPlayers = 2;
        public const int ThreePlayers = 3;
        public const int MaximumPlayers = 4;
        public const int Target100 = 100;
        public const int Target150 = 150;
        public const int Target200 = 200;
        public const int Target250 = 250;

        internal const int ScoringMultiple = 5;

        internal static bool IsValidTarget(int points)
        {
            return points == Target100 || points == Target150
                || points == Target200 || points == Target250;
        }

        internal static bool IsValidPlayerCount(int count)
        {
            return count >= MinimumPlayers && count <= MaximumPlayers;
        }
    }
}
