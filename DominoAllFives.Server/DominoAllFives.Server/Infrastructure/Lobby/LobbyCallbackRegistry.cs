using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Services;

namespace DominoAllFives.Server.Infrastructure.Lobby
{
    internal sealed class LobbyCallbackRegistry
    {
        private readonly ConcurrentDictionary<int, SessionCallbackRegistration<ILobbyCallback>>
            _callbacks =
            new ConcurrentDictionary<int, SessionCallbackRegistration<ILobbyCallback>>();

        public bool RegisterCallback(
            int playerId,
            SessionCallbackRegistration<ILobbyCallback> registration)
        {
            if (playerId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            while (SessionManager.IsActive(registration.SessionKey))
            {
                if (!_callbacks.TryGetValue(playerId,
                    out SessionCallbackRegistration<ILobbyCallback> current))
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
            out SessionCallbackRegistration<ILobbyCallback> registration)
        {
            if (playerId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (_callbacks.TryGetValue(playerId,
                out SessionCallbackRegistration<ILobbyCallback> current)
                && SessionManager.IsActive(current.SessionKey)
                && _callbacks.TryGetValue(playerId,
                    out SessionCallbackRegistration<ILobbyCallback> latest)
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
            foreach (KeyValuePair<int, SessionCallbackRegistration<ILobbyCallback>> entry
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
            SessionCallbackRegistration<ILobbyCallback> registration)
        {
            ICollection<KeyValuePair<int, SessionCallbackRegistration<ILobbyCallback>>> entries =
                _callbacks;
            if (entries.Remove(new KeyValuePair<int, SessionCallbackRegistration<ILobbyCallback>>(
                playerId, registration)))
            {
                LobbyManager.Instance.MarkDisconnected(
                    playerId, registration.SessionKey, DateTime.UtcNow);
            }
        }
    }
}
