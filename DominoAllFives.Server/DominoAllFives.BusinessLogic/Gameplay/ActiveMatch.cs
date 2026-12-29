using System;
using System.Collections.Generic;
using System.Diagnostics;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Gameplay;

namespace DominoAllFives.BusinessLogic.Gameplay
{
    internal sealed class ActiveMatch
    {
        private const int ReconnectSeconds = 45;
        private readonly Dictionary<int, string> _sessions = new Dictionary<int, string>();
        private readonly Dictionary<int, long> _disconnected = new Dictionary<int, long>();
        private volatile MatchSaveStatus _saveStatus;

        public Match Match { get; }
        internal MatchUpdateQueue PendingUpdates { get; }
        public DateTime? FinishedAt { get; private set; }

        public MatchHistoryController History { get; }

        public MatchSaveStatus SaveStatus
        {
            get => _saveStatus;
            set => _saveStatus = value;
        }

        public ActiveMatch(Match match, MatchHistoryController history)
        {
            Match = match ?? throw new ArgumentNullException(nameof(match));
            History = history;
            SaveStatus = history == null ? MatchSaveStatus.NotApplicable : MatchSaveStatus.Pending;
            PendingUpdates = new MatchUpdateQueue(match.MatchId);
            foreach (MatchPlayer player in match.Players)
            {
                _sessions[player.PlayerId] = SessionManager.FindPlayerSessionKey(player.PlayerId);
                _disconnected[player.PlayerId] = Stopwatch.GetTimestamp();
            }
        }

        public void SetConnected(int playerId, bool connected, long now)
        {
            if (connected)
            {
                // A late connection must not revive a match between two timer checks.
                if (!ChannelExpired(playerId, now))
                {
                    _disconnected.Remove(playerId);
                }
            }
            else if (!_disconnected.ContainsKey(playerId))
            {
                _disconnected.Add(playerId, now);
            }
        }

        public int? GetExpiredPlayer(long now)
        {
            foreach (KeyValuePair<int, string> session in _sessions)
            {
                if (!SessionManager.IsActive(session.Value) || ChannelExpired(session.Key, now))
                {
                    return session.Key;
                }
            }
            return null;
        }

        private bool ChannelExpired(int playerId, long now)
        {
            return _disconnected.TryGetValue(playerId, out long since)
                && now - since >= ReconnectSeconds * Stopwatch.Frequency;
        }

        public void RecordMatchFinish()
        {
            if (Match.Phase != MatchState.InProgress && !FinishedAt.HasValue)
            {
                FinishedAt = DateTime.UtcNow;
                _sessions.Clear();
                _disconnected.Clear();
            }
        }
    }
}
