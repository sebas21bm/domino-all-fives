using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.BusinessLogic.Gameplay;
using GameplayContracts = DominoAllFives.Contracts.Gameplay;

namespace DominoAllFives.BusinessLogic.Managers
{
    public sealed class MatchManager
    {
        private const int MatchRetentionMinutes = 30;

        private static readonly MatchManager instance = new MatchManager();

        private readonly object _syncRoot = new object();
        private readonly Dictionary<int, ActiveMatch> _matches =
            new Dictionary<int, ActiveMatch>();

        public static MatchManager Instance
        {
            get
            {
                return instance;
            }
        }

        public void CreateMatch(int matchId, IEnumerable<int> players, int targetPoints,
            MatchHistoryController history = null)
        {
            lock (_syncRoot)
            {
                foreach (KeyValuePair<int, ActiveMatch> entry in _matches.ToArray())
                {
                    if (HasExpired(entry.Value))
                    {
                        _matches.Remove(entry.Key);
                    }
                }

                ActiveMatch active;
                if (!_matches.TryGetValue(matchId, out active))
                {
                    DeckGenerator deckGenerator = new DeckGenerator();
                    List<Tile> initialDeck = deckGenerator.Generate();
                    Match match = new Match(matchId, players, targetPoints, initialDeck);
                    active = new ActiveMatch(match, history);
                    _matches.Add(matchId, active);
                }
            }
        }

        public void RemoveMatch(int matchId)
        {
            lock (_syncRoot)
            {
                _matches.Remove(matchId);
            }
        }

        public bool AcceptsSession(int matchId, int playerId, string sessionKey)
        {
            lock (_syncRoot)
            {
                return _matches.TryGetValue(matchId, out ActiveMatch active)
                    && active.AcceptsSession(playerId, sessionKey);
            }
        }

        public void SetConnected(int matchId, int playerId, bool connected)
        {
            lock (_syncRoot)
            {
                if (_matches.TryGetValue(
                    matchId, out ActiveMatch active) && !active.FinishedAt.HasValue)
                {
                    active.SetConnected(playerId, connected, Stopwatch.GetTimestamp());
                }
            }
        }

        public List<MatchUpdate> CancelExpiredMatches()
        {
            List<MatchUpdate> updates = new List<MatchUpdate>();
            lock (_syncRoot)
            {
                long now = Stopwatch.GetTimestamp();
                foreach (ActiveMatch active in _matches.Values.ToArray())
                {
                    if (HasExpired(active))
                    {
                        _matches.Remove(active.Match.MatchId);
                        continue;
                    }

                    int? expired = ExpiredParticipant(active, now);
                    if (expired.HasValue)
                    {
                        updates.Add(LeaveMatch(active.Match.MatchId, expired.Value));
                    }
                }
            }
            return updates;
        }

        public GameplayContracts.MatchView GetMatchView(int matchId, int playerId)
        {
            lock (_syncRoot)
            {
                ActiveMatch active = GetActiveMatch(matchId);
                active.Match.GetPlayer(playerId);
                return CreateView(active);
            }
        }

        public GameplayContracts.PlayerHand GetPlayerHand(int matchId, int playerId)
        {
            lock (_syncRoot)
            {
                Match match = GetActiveMatch(matchId).Match;
                return MatchContractMapper.CreatePlayerHand(match, playerId);
            }
        }

        public MatchUpdate PlayTile(
            int matchId,
            int playerId,
            Move move)
        {
            lock (_syncRoot)
            {
                ActiveMatch activeMatch = GetActiveMatch(matchId);
                if (ExpiredParticipant(activeMatch, Stopwatch.GetTimestamp()) is int expired)
                {
                    return LeaveMatch(matchId, expired);
                }

                Match match = activeMatch.Match;
                match.GetPlayer(playerId);
                RoundSummary previousRound = match.LastRound;
                long previousVersion = match.Version;

                match.Play(
                    playerId,
                    move.TileId,
                    move.End,
                    move.ExpectedVersion);
                return CreateUpdate(
                    activeMatch,
                    previousRound,
                    previousVersion);
            }
        }

        public MatchUpdate DrawTiles(int matchId, int playerId, long expectedVersion)
        {
            lock (_syncRoot)
            {
                ActiveMatch activeMatch = GetActiveMatch(matchId);
                if (ExpiredParticipant(activeMatch, Stopwatch.GetTimestamp()) is int expired)
                {
                    return LeaveMatch(matchId, expired);
                }

                Match match = activeMatch.Match;
                match.GetPlayer(playerId);
                RoundSummary previousRound = match.LastRound;
                long previousVersion = match.Version;

                match.Draw(playerId, expectedVersion);
                return CreateUpdate(
                    activeMatch,
                    previousRound,
                    previousVersion);
            }
        }

        public MatchUpdate PassTurn(int matchId, int playerId, long expectedVersion)
        {
            lock (_syncRoot)
            {
                ActiveMatch activeMatch = GetActiveMatch(matchId);
                if (ExpiredParticipant(activeMatch, Stopwatch.GetTimestamp()) is int expired)
                {
                    return LeaveMatch(matchId, expired);
                }

                Match match = activeMatch.Match;
                match.GetPlayer(playerId);
                RoundSummary previousRound = match.LastRound;
                long previousVersion = match.Version;

                match.Pass(playerId, expectedVersion);
                return CreateUpdate(
                    activeMatch,
                    previousRound,
                    previousVersion);
            }
        }

        public MatchUpdate LeaveMatch(int matchId, int playerId)
        {
            lock (_syncRoot)
            {
                ActiveMatch activeMatch = GetActiveMatch(matchId);
                Match match = activeMatch.Match;
                match.GetPlayer(playerId);
                RoundSummary previousRound = match.LastRound;
                long previousVersion = match.Version;

                match.Cancel(playerId);
                return CreateUpdate(
                    activeMatch,
                    previousRound,
                    previousVersion);
            }
        }

        public List<int> GetChatRecipientIds(int matchId, int senderId)
        {
            if (matchId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(matchId));
            }

            if (senderId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(senderId));
            }

            lock (_syncRoot)
            {
                ActiveMatch active;
                if (!_matches.TryGetValue(matchId, out active)
                    || active.Match.Phase != MatchState.InProgress)
                {
                    throw new ChatRuleException(ChatIssue.PlayerNotInChat);
                }

                bool isParticipant = false;
                List<int> recipientIds = new List<int>();
                foreach (MatchPlayer player in active.Match.Players)
                {
                    if (player.PlayerId == senderId)
                    {
                        isParticipant = true;
                    }

                    if (player.PlayerId > 0)
                    {
                        recipientIds.Add(player.PlayerId);
                    }
                }

                if (!isParticipant)
                {
                    throw new ChatRuleException(ChatIssue.PlayerNotInChat);
                }

                return recipientIds;
            }
        }

        private static GameplayContracts.MatchView CreateView(ActiveMatch active)
        {
            GameplayContracts.MatchView view = MatchContractMapper.CreateMatchView(active.Match);
            if (view.Result != null)
            {
                view.Result.SaveStatus = active.SaveStatus;
            }
            return view;
        }

        private static MatchUpdate CreateUpdate(
            ActiveMatch activeMatch,
            RoundSummary previousRound,
            long previousVersion)
        {
            Match match = activeMatch.Match;
            activeMatch.RecordMatchFinish();

            GameplayContracts.MatchView view = CreateView(activeMatch);
            bool hasStateChange = previousVersion != match.Version;
            MatchUpdate update = new MatchUpdate
            {
                View = view,
                HasStateChange = hasStateChange,
                PendingUpdates = activeMatch.PendingUpdates
            };

            if (!hasStateChange)
            {
                return update;
            }

            update.Hands = CreateHandsSnapshot(match);

            if (!ReferenceEquals(previousRound, match.LastRound))
            {
                update.Round = view.LastRound;
            }

            if (match.Phase != MatchState.InProgress)
            {
                update.Result = view.Result;
                update.FinishedMatch = activeMatch;
            }

            activeMatch.PendingUpdates.Enqueue(update);
            return update;
        }

        private static IReadOnlyList<GameplayContracts.PlayerHand> CreateHandsSnapshot(Match match)
        {
            List<GameplayContracts.PlayerHand> hands = new List<GameplayContracts.PlayerHand>();
            foreach (MatchPlayer player in match.Players)
            {
                GameplayContracts.PlayerHand hand = MatchContractMapper.CreatePlayerHand(
                    match,
                    player.PlayerId);
                hands.Add(hand);
            }

            return hands.AsReadOnly();
        }

        // The same deadline applies to moves received between timer checks.
        private static int? ExpiredParticipant(ActiveMatch active, long now)
        {
            return active.TracksConnections && !active.FinishedAt.HasValue
                ? active.GetExpiredPlayer(now) : null;
        }

        private static bool HasExpired(ActiveMatch active)
        {
            return active.FinishedAt.HasValue
                && DateTime.UtcNow - active.FinishedAt.Value
                    > TimeSpan.FromMinutes(MatchRetentionMinutes);
        }

        private ActiveMatch GetActiveMatch(int matchId)
        {
            ActiveMatch active;
            if (!_matches.TryGetValue(matchId, out active))
            {
                throw new MatchRuleException(MatchIssue.MatchNotFound);
            }

            if (HasExpired(active))
            {
                _matches.Remove(matchId);
                throw new MatchRuleException(MatchIssue.MatchNotFound);
            }

            return active;
        }
    }
}
