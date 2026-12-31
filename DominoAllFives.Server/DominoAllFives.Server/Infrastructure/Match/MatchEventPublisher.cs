using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Gameplay;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Gameplay;
using DominoAllFives.Contracts.Services;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Server.Infrastructure
{
    internal sealed class MatchEventPublisher
    {
        private readonly MatchCallbackRegistry _callbacks;
        private readonly ILogger<MatchEventPublisher> _logger;

        public MatchEventPublisher(
            MatchCallbackRegistry callbacks,
            ILogger<MatchEventPublisher> logger)
        {
            _callbacks = callbacks ?? throw new ArgumentNullException(nameof(callbacks));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public event Action<int> MatchEnded;

        public void PublishPending(MatchUpdate notification)
        {
            if (notification == null)
            {
                throw new ArgumentNullException(nameof(notification));
            }

            MatchUpdateQueue queue = notification.PendingUpdates;
            if (queue == null)
            {
                throw new ArgumentException("The update has no committed publication queue.");
            }

            if (queue.TryStartPublishing())
            {
                ThreadPool.QueueUserWorkItem(DrainQueue, queue);
            }
        }

        internal void FinishMatch(int matchId, Action saveResult)
        {
            try
            {
                saveResult();
            }
            catch (SqlException ex)
            {
                LogSaveFailure(ex, matchId);
            }
            catch (DataException ex)
            {
                LogSaveFailure(ex, matchId);
            }
            catch (TimeoutException ex)
            {
                LogSaveFailure(ex, matchId);
            }
            catch (InvalidOperationException ex)
            {
                LogSaveFailure(ex, matchId);
            }
            finally
            {
                MatchEnded?.Invoke(matchId);
            }
        }

        private void LogSaveFailure(Exception error, int matchId)
        {
            _logger.LogError(
                error, "Could not confirm persistence for match {MatchId}.", matchId);
        }

        private void LogDeliveryFailure(Exception error, int matchId)
        {
            _logger.LogError(error, "Match {MatchId} callback delivery failed.", matchId);
        }

        private void DrainQueue(object state)
        {
            MatchUpdateQueue queue = (MatchUpdateQueue)state;
            MatchUpdate notification;
            while (queue.TryDequeue(out notification))
            {
                if (notification.Result != null)
                {
                    FinishMatch(notification.View.MatchId, notification.SaveResult);
                }

                try
                {
                    Deliver(notification);
                }
                catch (CommunicationException ex)
                {
                    LogDeliveryFailure(ex, notification.View.MatchId);
                }
                catch (TimeoutException ex)
                {
                    LogDeliveryFailure(ex, notification.View.MatchId);
                }
                catch (InvalidOperationException ex)
                {
                    LogDeliveryFailure(ex, notification.View.MatchId);
                }
                finally
                {
                    if (notification.Result != null)
                    {
                        Release(notification.View.MatchId);
                    }
                }
            }
        }

        private void Deliver(MatchUpdate notification)
        {
            List<MatchCallbackRegistration> recipients =
                _callbacks.GetCallbacks(notification.View.MatchId);

            foreach (MatchCallbackRegistration recipient in recipients)
            {
                if (!CanNotify(recipient))
                {
                    _callbacks.Remove(recipient);
                    continue;
                }

                try
                {
                    IMatchCallback callback = recipient.Callback;
                    callback.OnMatchChanged(notification.View);
                    PlayerHand hand = notification.Hands.Single(
                        current => current.PlayerId == recipient.PlayerId);
                    if (CanNotify(recipient))
                    {
                        callback.OnPrivateHandChanged(hand);
                    }

                    if (notification.Round != null && CanNotify(recipient))
                    {
                        callback.OnRoundFinished(notification.Round);
                    }

                    if (notification.Result != null && CanNotify(recipient))
                    {
                        callback.OnMatchFinished(notification.Result);
                    }
                }
                catch (CommunicationException ex)
                {
                    RemoveFailed(recipient, ex);
                }
                catch (TimeoutException ex)
                {
                    RemoveFailed(recipient, ex);
                }
                catch (InvalidOperationException ex)
                {
                    RemoveFailed(recipient, ex);
                }
            }
        }

        private bool CanNotify(MatchCallbackRegistration registration)
        {
            return _callbacks.IsRegistered(registration)
                && SessionManager.IsActive(registration.SessionKey);
        }

        private void Release(int matchId)
        {
            List<MatchCallbackRegistration> callbacks = _callbacks.GetCallbacks(matchId);

            foreach (MatchCallbackRegistration callback in callbacks)
            {
                _callbacks.Remove(callback);
            }
        }

        private void RemoveFailed(MatchCallbackRegistration recipient, Exception ex)
        {
            _callbacks.Remove(recipient);
            _logger.LogDebug(
                ex,
                "Match callback failed for player {PlayerId}.",
                recipient.PlayerId);
        }
    }
}
