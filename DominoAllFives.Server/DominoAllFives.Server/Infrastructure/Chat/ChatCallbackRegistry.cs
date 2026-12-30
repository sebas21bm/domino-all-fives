using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Services;

namespace DominoAllFives.Server.Infrastructure.Chat
{
    internal sealed class ChatCallbackRegistry
    {
        private readonly ConcurrentDictionary<int, SessionCallbackRegistration<IChatCallback>>
            _callbacks =
            new ConcurrentDictionary<int, SessionCallbackRegistration<IChatCallback>>();

        public bool RegisterCallback(
            int playerId,
            SessionCallbackRegistration<IChatCallback> registration)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (registration == null)
            {
                throw new ArgumentNullException(nameof(registration));
            }

            while (SessionManager.IsActive(registration.SessionKey))
            {
                if (!_callbacks.TryGetValue(
                    playerId,
                    out SessionCallbackRegistration<IChatCallback> current))
                {
                    if (_callbacks.TryAdd(playerId, registration))
                    {
                        return true;
                    }
                }
                else if (current.SessionKey != registration.SessionKey
                    && SessionManager.IsActive(current.SessionKey))
                {
                    return false;
                }
                else if (_callbacks.TryUpdate(playerId, registration, current))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryGetRegistration(
            int playerId,
            out SessionCallbackRegistration<IChatCallback> registration)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (_callbacks.TryGetValue(
                playerId,
                out SessionCallbackRegistration<IChatCallback> current)
                && SessionManager.IsActive(current.SessionKey)
                && _callbacks.TryGetValue(
                    playerId,
                    out SessionCallbackRegistration<IChatCallback> latest)
                && ReferenceEquals(current, latest))
            {
                registration = current;
                return true;
            }

            registration = null;
            return false;
        }

        public void RemoveSession(string sessionKey)
        {
            foreach (KeyValuePair<int, SessionCallbackRegistration<IChatCallback>> entry
                in _callbacks)
            {
                if (string.Equals(entry.Value.SessionKey, sessionKey, StringComparison.Ordinal))
                {
                    RemoveCallback(entry.Key, entry.Value);
                }
            }
        }

        public void RemoveCallback(
            int playerId,
            SessionCallbackRegistration<IChatCallback> registration)
        {
            ICollection<KeyValuePair<int, SessionCallbackRegistration<IChatCallback>>> entries =
                _callbacks;
            entries.Remove(new KeyValuePair<int, SessionCallbackRegistration<IChatCallback>>(
                playerId,
                registration));
        }
    }
}