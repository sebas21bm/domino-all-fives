using System;
using System.ServiceModel;

using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Services;
using Microsoft.Extensions.Logging;
using LobbyModel = DominoAllFives.Contracts.Domain.Lobby;

namespace DominoAllFives.Server.Infrastructure.Lobby
{
    internal sealed class LobbyEventPublisher
    {
        private readonly LobbyCallbackRegistry _callbacks;
        private readonly ILogger<LobbyEventPublisher> _logger;

        public LobbyEventPublisher(
            LobbyCallbackRegistry callbacks,
            ILogger<LobbyEventPublisher> logger)
        {
            _callbacks = callbacks ?? throw new ArgumentNullException(nameof(callbacks));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void PublishLobbyChanged(LobbyModel lobby)
        {
            Publish(lobby, LobbyCallbackEvent.LobbyChanged, 0);
        }

        public void PublishLobbyClosed(LobbyModel lobby)
        {
            Publish(lobby, LobbyCallbackEvent.LobbyClosed, 0);
        }

        public void PublishMatchStarted(LobbyModel lobby, int matchId)
        {
            Publish(lobby, LobbyCallbackEvent.MatchStarted, matchId);
        }

        public void PublishPlayerExpelled(
            int playerId,
            SessionCallbackRegistration<ILobbyCallback> registration,
            bool banned)
        {
            if (registration == null)
            {
                return;
            }

            _callbacks.RemoveCallback(playerId, registration);
            try
            {
                registration.Callback.OnPlayerExpelled(banned);
            }
            catch (CommunicationException ex)
            {
                LogExpulsionCallbackFailure(playerId, ex);
            }
            catch (TimeoutException ex)
            {
                LogExpulsionCallbackFailure(playerId, ex);
            }
            catch (ObjectDisposedException ex)
            {
                LogExpulsionCallbackFailure(playerId, ex);
            }
        }

        private static void NotifyCallback(
            ILobbyCallback callback,
            LobbyCallbackEvent callbackEvent,
            LobbyModel lobby,
            int matchId)
        {
            switch (callbackEvent)
            {
                case LobbyCallbackEvent.LobbyChanged:
                    callback.OnLobbyChanged(lobby);
                    break;
                case LobbyCallbackEvent.LobbyClosed:
                    callback.OnLobbyClosed();
                    break;
                case LobbyCallbackEvent.MatchStarted:
                    callback.OnMatchStarted(matchId);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(callbackEvent));
            }
        }

        private void Publish(LobbyModel lobby, LobbyCallbackEvent callbackEvent, int matchId)
        {
            if (lobby == null)
            {
                throw new ArgumentNullException(nameof(lobby));
            }

            foreach (Player player in lobby.Participants)
            {
                SessionCallbackRegistration<ILobbyCallback> registration;
                if (!_callbacks.TryGetRegistration(player.PlayerId, out registration))
                {
                    continue;
                }

                try
                {
                    NotifyCallback(registration.Callback, callbackEvent, lobby, matchId);
                }
                catch (CommunicationException ex)
                {
                    RemoveFailedCallback(player.PlayerId, registration, ex);
                }
                catch (TimeoutException ex)
                {
                    RemoveFailedCallback(player.PlayerId, registration, ex);
                }
                catch (ObjectDisposedException ex)
                {
                    RemoveFailedCallback(player.PlayerId, registration, ex);
                }
            }
        }

        private void LogExpulsionCallbackFailure(int playerId, Exception ex)
        {
            _logger.LogDebug(
                ex,
                "Expulsion callback failed for player {PlayerId}.",
                playerId);
        }

        private void RemoveFailedCallback(
            int playerId,
            SessionCallbackRegistration<ILobbyCallback> registration,
            Exception ex)
        {
            _callbacks.RemoveCallback(playerId, registration);
            _logger.LogDebug(
                ex,
                "Lobby callback failed for player {PlayerId}.",
                playerId);
        }

        private enum LobbyCallbackEvent
        {
            LobbyChanged,
            LobbyClosed,
            MatchStarted
        }
    }
}