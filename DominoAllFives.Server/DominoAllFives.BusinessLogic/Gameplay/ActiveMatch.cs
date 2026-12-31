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
        private const int SilenceSeconds = 15;
        private const int ReconnectSeconds = 45;

        private readonly Dictionary<int, long> _lastContact = new Dictionary<int, long>();
        private readonly Dictionary<int, string> _sessions = new Dictionary<int, string>();
        private readonly Dictionary<int, long> _disconnected = new Dictionary<int, long>();
        private volatile MatchSaveStatus _saveStatus;

        public bool TracksConnections { get; }
        public Match Match { get; }
        internal MatchUpdateQueue PendingUpdates { get; }
        public DateTime? FinishedAt { get; private set; }
        public MatchHistoryController History { get; }

        public MatchSaveStatus SaveStatus
        {
            get
            {
                return _saveStatus;
            }
            set
            {
                _saveStatus = value;
            }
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

            TracksConnections = history != null || !_sessions.ContainsValue(null);
        }

        public bool AcceptsSession(int playerId, string sessionKey)
        {
            return _sessions.TryGetValue(playerId, out string original) && original == sessionKey;
        }

        public void SetConnected(int playerId, bool connected, long now)
        {
            if (connected)
            {
                // A late connection must not revive a match between two timer checks.
                if (!ChannelExpired(playerId, now))
                {
                    _disconnected.Remove(playerId);
                    _lastContact[playerId] = now;
                }
            }
            else if (!_disconnected.ContainsKey(playerId))
            {
                long detected = _lastContact.TryGetValue(playerId, out long last)
                    ? Math.Min(now, last + SilenceSeconds * Stopwatch.Frequency) : now;
                _disconnected.Add(playerId, detected);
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

        public void RecordMatchFinish()
        {
            if (Match.Phase != MatchState.InProgress && !FinishedAt.HasValue)
            {
                FinishedAt = DateTime.UtcNow;
                _lastContact.Clear();
                _disconnected.Clear();
            }
        }

        private bool ChannelExpired(int playerId, long now)
        {
            if (_disconnected.TryGetValue(playerId, out long since))
            {
                return now - since >= ReconnectSeconds * Stopwatch.Frequency;
            }

            return _lastContact.TryGetValue(playerId, out long last)
                && now - last >= (SilenceSeconds + ReconnectSeconds) * Stopwatch.Frequency;
        }
    }
}
