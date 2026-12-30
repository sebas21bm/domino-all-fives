using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Services;

namespace DominoAllFives.Server.Infrastructure
{
    internal sealed class MatchCallbackRegistry
    {
        private readonly object _connectionLock = new object();
        private readonly ConcurrentDictionary<Tuple<int, int>, MatchCallbackRegistration>
            _callbacks =
            new ConcurrentDictionary<Tuple<int, int>, MatchCallbackRegistration>();

        public bool Register(MatchCallbackRegistration registration)
        {
            Tuple<int, int> key = Tuple.Create(registration.MatchId, registration.PlayerId);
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
                MatchManager.Instance.SetConnected(registration.MatchId, registration.PlayerId, true);
                return true;
            }
        }

        public void Remove(MatchCallbackRegistration registration)
        {
            Tuple<int, int> key = Tuple.Create(registration.MatchId, registration.PlayerId);
            RemoveEntry(key, registration);
        }

        public bool IsRegistered(MatchCallbackRegistration registration)
        {
            Tuple<int, int> key = Tuple.Create(registration.MatchId, registration.PlayerId);
            return _callbacks.TryGetValue(key, out MatchCallbackRegistration current)
                && ReferenceEquals(current, registration);
        }

        public void RemoveSession(string sessionKey)
        {
            foreach (KeyValuePair<Tuple<int, int>, MatchCallbackRegistration> entry in _callbacks)
            {
                if (string.Equals(entry.Value.SessionKey, sessionKey, StringComparison.Ordinal))
                {
                    RemoveEntry(entry.Key, entry.Value);
                }
            }
        }

        public List<MatchCallbackRegistration> GetCallbacks(int matchId)
        {
            if (matchId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(matchId));
            }

            return _callbacks.Values
                .Where(registration => registration.MatchId == matchId)
                .ToList();
        }

        private void RemoveEntry(Tuple<int, int> key, MatchCallbackRegistration registration)
        {
            ICollection<KeyValuePair<Tuple<int, int>, MatchCallbackRegistration>> entries =
                _callbacks;
            lock (_connectionLock)
            {
                if (entries.Remove(new KeyValuePair<Tuple<int, int>, MatchCallbackRegistration>(
                    key, registration)))
                {
                    MatchManager.Instance.SetConnected(registration.MatchId, registration.PlayerId, false);
                }
            }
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
