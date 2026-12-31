using System;
using DominoAllFives.Client.WPF.Localization;
using System.Collections.Generic;
using System.Globalization;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Models
{
    /// <summary>Displays a completed match in the player's local time.</summary>
    public sealed class MatchHistoryEntry
    {
        public string MatchDate { get; }
        public string MatchTime { get; }
        public string WinnerName { get; }
        public IReadOnlyList<MatchParticipantRecord> Participants { get; }

        public MatchHistoryEntry(MatchRecord match, CultureInfo culture)
        {
            DateTime localTime = match.PlayedAt.ToLocalTime();
            MatchDate = localTime.ToString("d", culture);
            MatchTime = localTime.ToString("HH:mm", culture);
            Participants = match.Participants;
            WinnerName = match.GuestWon ? LanguageManager.Instance["History_lblGuest"]
                : string.Empty;
            foreach (MatchParticipantRecord participant in Participants)
            {
                if (!match.GuestWon && participant.Position == 1)
                {
                    WinnerName = participant.Username;
                    break;
                }
            }
        }
    }
}
