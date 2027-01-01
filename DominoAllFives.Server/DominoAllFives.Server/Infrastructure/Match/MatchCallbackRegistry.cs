using System;
using System.Collections.Generic;
using System.Linq;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Services;

namespace DominoAllFives.Server.Infrastructure
{
    internal sealed class MatchCallbackRegistry
    {
        private readonly object _connectionLock = new object();
        private readonly Dictionary<(int MatchId, int PlayerId), MatchCallbackRegistration>
            _callbacks = new Dictionary<(int, int), MatchCallbackRegistration>();

        public bool Register(MatchCallbackRegistration registration)
        {
            (int, int) key = (registration.MatchId, registration.PlayerId);
            lock (_connectionLock)
            {
                if (!SessionManager.IsActive(registration.SessionKey))
                {
                    return false;
                }

                if (_callbacks.TryGetValue(key, out MatchCallbackRegistration current)
                    && current.SessionKey != registration.SessionKey
                    && SessionManager.IsActive(current.SessionKey))
                {
                    return false;
                }

                _callbacks[key] = registration;
                SetConnected(registration, true);
                return true;
            }
        }

        public void Remove(MatchCallbackRegistration registration)
        {
            lock (_connectionLock)
            {
                if (IsCurrent(registration))
                {
                    _callbacks.Remove((registration.MatchId, registration.PlayerId));
                    SetConnected(registration, false);
                }
            }
        }

        public bool IsRegistered(MatchCallbackRegistration registration)
        {
            lock (_connectionLock)
            {
                return IsCurrent(registration);
            }
        }

        public bool RefreshConnection(MatchCallbackRegistration registration)
        {
            lock (_connectionLock)
            {
                if (!IsCurrent(registration) || !SessionManager.IsActive(registration.SessionKey))
                {
                    return false;
                }

                SetConnected(registration, true);
                return true;
            }
        }

        public void RemoveSession(string sessionKey)
        {
            List<MatchCallbackRegistration> expired;
            lock (_connectionLock)
            {
                expired = _callbacks.Values
                    .Where(entry => entry.SessionKey == sessionKey)
                    .ToList();
            }

            foreach (MatchCallbackRegistration entry in expired)
            {
                Remove(entry);
            }
        }

        public List<MatchCallbackRegistration> GetCallbacks(int matchId)
        {
            if (matchId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(matchId));
            }

            lock (_connectionLock)
            {
                return _callbacks.Values
                    .Where(registration => registration.MatchId == matchId)
                    .ToList();
            }
        }

        private bool IsCurrent(MatchCallbackRegistration registration)
        {
            return registration != null
                && _callbacks.TryGetValue(
                    (registration.MatchId, registration.PlayerId),
                    out MatchCallbackRegistration current)
                && ReferenceEquals(current, registration);
        }

        private static void SetConnected(MatchCallbackRegistration registration, bool connected)
        {
            MatchManager.Instance.SetConnected(
                registration.MatchId, registration.PlayerId, connected);
        }
    }

    internal sealed class MatchCallbackRegistration
    {
        public int MatchId { get; }
        public int PlayerId { get; }
        public IMatchCallback Callback { get; }
        public string SessionKey { get; }

        public MatchCallbackRegistration(
            int matchId,
            int playerId,
            IMatchCallback callback,
            string sessionKey)
        {
            if (matchId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(matchId));
            }

            if (playerId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new ArgumentException(null, nameof(sessionKey));
            }

            MatchId = matchId;
            PlayerId = playerId;
            Callback = callback;
            SessionKey = sessionKey;
        }
    }
}
