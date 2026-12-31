using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Logging;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Server.Infrastructure
{
    /// <summary>Routes social invalidations to the current authenticated subscriptions.</summary>
    internal static class SocialSubscriptions
    {
        private static readonly ConcurrentDictionary<int, Subscription> subscriptions =
            new ConcurrentDictionary<int, Subscription>();
        private static readonly ILogger logger =
            LoggerFactoryProvider.Instance.CreateLogger(typeof(SocialSubscriptions).FullName);

        static SocialSubscriptions()
        {
            SessionManager.SessionEnded += RemoveSession;
            SessionManager.RegisteredPresenceChanged += QueuePresenceChange;
        }

        public static bool Register(
            int playerId, string sessionKey, ISocialCallback callback, IContextChannel channel)
        {
            Subscription subscription = new Subscription(playerId, sessionKey, callback, channel);
            while (SessionManager.IsActive(sessionKey))
            {
                if (!subscriptions.TryGetValue(playerId, out Subscription previous))
                {
                    if (!subscriptions.TryAdd(playerId, subscription))
                    {
                        continue;
                    }
                }
                else
                {
                    if (!subscriptions.TryUpdate(playerId, subscription, previous))
                    {
                        continue;
                    }

                    previous.Detach();
                }

                if (subscription.IsActive())
                {
                    return true;
                }

                break;
            }

            Remove(subscription);
            return false;
        }

        public static void Invalidate(int playerId)
        {
            if (subscriptions.TryGetValue(playerId, out Subscription subscription))
            {
                subscription.QueueInvalidation();
            }
        }

        private static void QueuePresenceChange(int playerId)
        {
            if (!subscriptions.IsEmpty)
            {
                ThreadPool.QueueUserWorkItem(PublishPresenceChange, playerId);
            }
        }

        private static void PublishPresenceChange(object state)
        {
            try
            {
                int[] friends = SocialController.GetFriendIds((int)state);
                foreach (int friendId in friends)
                {
                    Invalidate(friendId);
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is EntityException)
            {
                logger.LogWarning(ex, "Could not retrieve recipients for a presence change.");
            }
        }

        private static void RemoveSession(string sessionKey)
        {
            foreach (Subscription subscription in subscriptions.Values)
            {
                if (string.Equals(subscription.Registration.SessionKey, sessionKey,
                    StringComparison.Ordinal))
                {
                    Remove(subscription);
                }
            }
        }

        private static void Remove(Subscription subscription)
        {
            ICollection<KeyValuePair<int, Subscription>> entries = subscriptions;
            entries.Remove(
                new KeyValuePair<int, Subscription>(subscription.PlayerId, subscription));
            subscription.Detach();
        }

        private sealed class Subscription
        {
            private readonly IContextChannel _channel;
            private readonly object _notificationLock = new object();
            private bool _outdated;
            private bool _publishing;

            internal int PlayerId { get; }
            internal SessionCallbackRegistration<ISocialCallback> Registration { get; }

            internal Subscription(
                int playerId, string sessionKey, ISocialCallback callback, IContextChannel channel)
            {
                PlayerId = playerId;
                Registration = new SessionCallbackRegistration<ISocialCallback>(
                    callback, sessionKey);
                _channel = channel;
                _channel.Closed += OnChannelEnded;
                _channel.Faulted += OnChannelEnded;
            }

            internal bool IsActive()
            {
                return _channel.State == CommunicationState.Opened
                    && SessionManager.IsActive(Registration.SessionKey)
                    && subscriptions.TryGetValue(PlayerId, out Subscription current)
                    && ReferenceEquals(this, current);
            }

            internal void Detach()
            {
                _channel.Closed -= OnChannelEnded;
                _channel.Faulted -= OnChannelEnded;
            }

            internal void QueueInvalidation()
            {
                lock (_notificationLock)
                {
                    _outdated = true;
                    if (_publishing)
                    {
                        return;
                    }

                    _publishing = true;
                }

                ThreadPool.QueueUserWorkItem(Notify);
            }

            private void OnChannelEnded(object sender, EventArgs args)
            {
                Remove(this);
            }

            private void Notify(object state)
            {
                while (TakeInvalidation())
                {
                    if (!IsActive())
                    {
                        Remove(this);
                        return;
                    }

                    try
                    {
                        if (!SocialController.IsAvailable(PlayerId))
                        {
                            SessionManager.RemoveSession(Registration.SessionKey);
                            return;
                        }

                        if (!IsActive())
                        {
                            return;
                        }

                        Registration.Callback.OnSocialChanged();
                    }
                    catch (Exception ex) when (ex is CommunicationException
                        || ex is TimeoutException
                        || ex is ObjectDisposedException)
                    {
                        Remove(this);
                        logger.LogDebug(
                            ex, "Social callback failed for player {PlayerId}.", PlayerId);
                        AbortChannel();
                        return;
                    }
                    catch (Exception ex) when (ex is SqlException || ex is EntityException)
                    {
                        logger.LogWarning(ex, "Could not validate a social callback recipient.");
                    }
                }
            }

            private bool TakeInvalidation()
            {
                lock (_notificationLock)
                {
                    if (_outdated)
                    {
                        _outdated = false;
                        return true;
                    }

                    _publishing = false;
                    return false;
                }
            }

            private void AbortChannel()
            {
                try
                {
                    _channel.Abort();
                }
                catch (Exception ex) when (ex is CommunicationException
                    || ex is TimeoutException || ex is ObjectDisposedException)
                {
                    logger.LogDebug(ex, "Could not abort a failed social callback channel.");
                }
            }
        }
    }
}
