using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading;

using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Gameplay;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Logging;
using Microsoft.Extensions.Logging;
using Domain = DominoAllFives.BusinessLogic.Gameplay;

namespace DominoAllFives.Server
{
    [ServiceBehavior(
        InstanceContextMode = InstanceContextMode.PerSession,
        ConcurrencyMode = ConcurrencyMode.Reentrant,
        IncludeExceptionDetailInFaults = false)]
    public sealed class MatchService : IMatchService
    {
        private static readonly MatchController controller;
        private static readonly MatchCallbackRegistry callbacks;
        private static readonly MatchEventPublisher publisher;
        private static readonly ILogger<MatchService> logger;
        private static readonly Timer connectionTimer;

        private MatchCallbackRegistration _registration;
        private string _sessionKey;
        private int _playerId;
        private int _matchId;

        static MatchService()
        {
            controller = new MatchController(MatchManager.Instance);
            callbacks = new MatchCallbackRegistry();
            SessionManager.SessionEnded += callbacks.RemoveSession;
            ILogger<MatchEventPublisher> publisherLogger =
                LoggerFactoryProvider.CreateLogger<MatchEventPublisher>();
            publisher = new MatchEventPublisher(callbacks, publisherLogger);
            logger = LoggerFactoryProvider.CreateLogger<MatchService>();
            publisher.MatchEnded += LobbyManager.Instance.ReleaseMatch;
            publisher.MatchEnded += ReleaseMatchChat;
            TimeSpan interval = TimeSpan.FromSeconds(1);
            connectionTimer = new Timer(CheckConnections, null, interval, interval);
        }

        public MatchView OpenMatchSession(string sessionKey, int matchId)
        {
            int playerId = ValidateMatchAccess(sessionKey, matchId);
            IMatchCallback callback = OperationContext.Current.GetCallbackChannel<IMatchCallback>();
            MatchCallbackRegistration registration =
                new MatchCallbackRegistration(matchId, playerId, callback, sessionKey);
            if (!callbacks.Register(registration))
            {
                GetAuthenticatedPlayerId(sessionKey);
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            ICommunicationObject channel = callback as ICommunicationObject;
            bool keepCallback = false;
            try
            {
                if (channel != null)
                {
                    channel.Closed += OnChannelEnded;
                    channel.Faulted += OnChannelEnded;
                    if (channel.State == CommunicationState.Closed
                        || channel.State == CommunicationState.Faulted)
                    {
                        throw new CommunicationException(
                            "The match callback channel is unavailable.");
                    }
                }

                MatchView current = GetMatchView(matchId, playerId);
                GetAuthenticatedPlayerId(sessionKey);
                _registration = registration;
                _playerId = playerId;
                _matchId = matchId;
                _sessionKey = sessionKey;
                keepCallback = current.Phase == MatchStatus.InProgress
                    || current.Result?.SaveStatus == MatchSaveStatus.Pending;
                return current;
            }
            finally
            {
                if (!keepCallback)
                {
                    OnChannelEnded(channel, EventArgs.Empty);
                }
            }

            void OnChannelEnded(object sender, EventArgs eventArgs)
            {
                callbacks.Remove(registration);
                if (channel != null)
                {
                    channel.Closed -= OnChannelEnded;
                    channel.Faulted -= OnChannelEnded;
                }
            }
        }

        public MatchView GetMatch(int matchId)
        {
            ValidateSessionCanAccessMatch(matchId);
            MatchView view = GetMatchView(matchId, _playerId);
            if (view.Phase == MatchStatus.InProgress && !callbacks.RefreshConnection(_registration))
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            return view;
        }

        public PlayerHand GetHand(int matchId)
        {
            ValidateSessionCanAccessMatch(matchId);
            return GetPlayerHand(matchId, _playerId);
        }

        public void PlayTile(int matchId, DominoTile tile, BoardEnd end, long expectedVersion)
        {
            ValidateSessionCanAccessMatch(matchId);
            if (tile == null)
            {
                throw new FaultException<MatchIssue>(MatchIssue.TileNotOwned);
            }

            Move move = new Move(tile.TileId, (Domain.BoardEndPosition)end, expectedVersion);
            try
            {
                MatchUpdate update = controller.PlayTile(matchId, _playerId, move);
                publisher.PublishPending(update);
            }
            catch (Domain.MatchRuleException ex)
            {
                throw new FaultException<MatchIssue>((MatchIssue)ex.Issue);
            }
        }

        public void DrawTiles(int matchId, long expectedVersion)
        {
            ValidateSessionCanAccessMatch(matchId);
            try
            {
                MatchUpdate update = controller.DrawTiles(matchId, _playerId, expectedVersion);
                publisher.PublishPending(update);
            }
            catch (Domain.MatchRuleException ex)
            {
                throw new FaultException<MatchIssue>((MatchIssue)ex.Issue);
            }
        }

        public void PassTurn(int matchId, long expectedVersion)
        {
            ValidateSessionCanAccessMatch(matchId);
            try
            {
                MatchUpdate update = controller.PassTurn(matchId, _playerId, expectedVersion);
                publisher.PublishPending(update);
            }
            catch (Domain.MatchRuleException ex)
            {
                throw new FaultException<MatchIssue>((MatchIssue)ex.Issue);
            }
        }

        public void LeaveMatch(int matchId)
        {
            ValidateSessionCanAccessMatch(matchId);
            try
            {
                MatchUpdate update = controller.LeaveMatch(matchId, _playerId);
                publisher.PublishPending(update);
            }
            catch (Domain.MatchRuleException ex)
            {
                throw new FaultException<MatchIssue>((MatchIssue)ex.Issue);
            }
        }

        internal static void CreateMatch(
            int matchId,
            List<int> players,
            int target,
            MatchHistoryController history)
        {
            controller.CreateMatch(matchId, players, target, history);
        }

        private int ValidateMatchAccess(string sessionKey, int matchId)
        {
            if (_sessionKey != null)
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            int playerId = GetAuthenticatedPlayerId(sessionKey);
            GetMatchView(matchId, playerId);
            if (!MatchManager.Instance.AcceptsSession(matchId, playerId, sessionKey))
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            return playerId;
        }

        private static void CheckConnections(object state)
        {
            foreach (MatchUpdate cancellation in MatchManager.Instance.CancelExpiredMatches())
            {
                publisher.PublishPending(cancellation);
            }
        }

        private static void ReleaseMatchChat(int matchId)
        {
            ChatService.ClearContext(ChatScope.Match, matchId);
        }

        private static int GetAuthenticatedPlayerId(string sessionKey)
        {
            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }

            try
            {
                return SessionManager.GetParticipationId(sessionKey);
            }
            catch (KeyNotFoundException ex)
            {
                logger.LogDebug(ex, "The match session could not resolve the player.");
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
        }

        private static MatchView GetMatchView(int matchId, int playerId)
        {
            try
            {
                return controller.GetMatch(matchId, playerId);
            }
            catch (Domain.MatchRuleException ex)
            {
                throw new FaultException<MatchIssue>((MatchIssue)ex.Issue);
            }
        }

        private static PlayerHand GetPlayerHand(int matchId, int playerId)
        {
            try
            {
                return controller.GetPlayerHand(matchId, playerId);
            }
            catch (Domain.MatchRuleException ex)
            {
                throw new FaultException<MatchIssue>((MatchIssue)ex.Issue);
            }
        }

        private void ValidateSessionCanAccessMatch(int matchId)
        {
            if (GetAuthenticatedPlayerId(_sessionKey) != _playerId || matchId != _matchId
                || (!callbacks.IsRegistered(_registration)
                    && GetMatchView(matchId, _playerId).Phase == MatchStatus.InProgress))
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }
        }
    }
}