using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Player = DominoAllFives.Contracts.Domain.Player;
using StoredPlayer = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.BusinessLogic.Managers
{
    /// <summary>Owns the live identities and leases of the current server process.</summary>
    public static class SessionManager
    {
        private const int SessionAvatarMaximumDimension = 256;
        private const int SessionKeySizeInBytes = 32;
        private const string GuestNameFormat = "GUEST_{0}";
        private const int SessionDurationSeconds = 90;

        private static readonly long sessionDurationTicks =
            SessionDurationSeconds * Stopwatch.Frequency;
        private static readonly TimeSpan cleanupInterval = TimeSpan.FromSeconds(15);
        private static readonly object sessionLock = new object();
        private static readonly Dictionary<string, Session> sessions =
            new Dictionary<string, Session>(StringComparer.Ordinal);
        private static readonly Dictionary<int, Session> playerSessions =
            new Dictionary<int, Session>();
        private static readonly Timer cleanupTimer =
            new Timer(RemoveExpiredSessions, null, cleanupInterval, cleanupInterval);

        private static int cleanupRunning;
        private static int lastGuestNumber;

        /// <summary>Notifies local callback registries after a key is removed.</summary>
        public static event Action<string> SessionEnded;

        /// <summary>
        /// Releases a waiting guest's place even if the lobby channel was already lost.
        /// </summary>
        public static event Action<int> GuestSessionEnded;

        /// <summary>Signals a change to the presence of a registered player.</summary>
        public static event Action<int> RegisteredPresenceChanged;

        public static string CreateSession(int playerId)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            string sessionKey = GenerateSessionKey();
            Session expiredSession;
            lock (sessionLock)
            {
                long now = Stopwatch.GetTimestamp();
                if (playerSessions.TryGetValue(playerId, out expiredSession))
                {
                    if (expiredSession.ExpiresAt > now)
                    {
                        throw new AccountRuleException(AccountIssue.ActiveSession);
                    }

                    RemoveSessionInternal(expiredSession);
                }

                Session session = new Session(
                    sessionKey, now + sessionDurationTicks, playerId, null);
                sessions.Add(sessionKey, session);
                playerSessions.Add(playerId, session);
            }

            if (expiredSession != null)
            {
                SessionEnded?.Invoke(expiredSession.Key);
            }

            RegisteredPresenceChanged?.Invoke(playerId);
            return sessionKey;
        }

        public static GuestSession CreateGuestSession()
        {
            string sessionKey = GenerateSessionKey();
            lock (sessionLock)
            {
                lastGuestNumber = checked(lastGuestNumber + 1);
                string username = string.Format(
                    CultureInfo.InvariantCulture, GuestNameFormat, lastGuestNumber);
                GuestSession guest = new GuestSession(
                    Guid.NewGuid(), username, sessionKey, -lastGuestNumber);
                long expiresAt = Stopwatch.GetTimestamp() + sessionDurationTicks;
                Session session = new Session(sessionKey, expiresAt, null, guest);
                sessions.Add(sessionKey, session);
                playerSessions.Add(guest.ParticipationId, session);
                return guest;
            }
        }

        public static bool RenewSession(string sessionKey)
        {
            lock (sessionLock)
            {
                long now = Stopwatch.GetTimestamp();
                Session session = FindActiveSession(sessionKey, now);
                if (session == null)
                {
                    return false;
                }

                session.ExpiresAt = now + sessionDurationTicks;
                return true;
            }
        }

        public static bool IsActive(string sessionKey)
        {
            lock (sessionLock)
            {
                return FindActiveSession(sessionKey, Stopwatch.GetTimestamp()) != null;
            }
        }

        public static bool IsGuest(string sessionKey)
        {
            return GetActiveSession(sessionKey).Guest != null;
        }

        public static PlayerPresence GetPresence(int playerId)
        {
            lock (sessionLock)
            {
                bool isOnline = playerSessions.TryGetValue(playerId, out Session session)
                    && session.ExpiresAt > Stopwatch.GetTimestamp();
                return isOnline ? PlayerPresence.Online : PlayerPresence.Offline;
            }
        }

        /// <summary>
        /// Resolves a participant for gameplay without granting account permissions.
        /// </summary>
        public static int GetParticipationId(string sessionKey)
        {
            return GetActiveSession(sessionKey).ParticipationId;
        }

        public static int GetPlayerId(string sessionKey)
        {
            Session session = GetActiveSession(sessionKey);
            if (!session.PlayerId.HasValue)
            {
                throw new AccountRuleException(AccountIssue.GuestNotAllowed);
            }

            return session.PlayerId.Value;
        }

        public static Player GetPlayer(string sessionKey, ProfilePictureStorage pictureStorage)
        {
            if (pictureStorage == null)
            {
                throw new ArgumentNullException(nameof(pictureStorage));
            }

            Session session = GetActiveSession(sessionKey);
            if (session.Guest != null)
            {
                return new Player
                {
                    PlayerId = session.Guest.ParticipationId,
                    Username = session.Guest.Username,
                    Picture = ProfilePicture.FromStoredContent(null),
                    Presence = PlayerPresence.Online,
                    IsGuest = true
                };
            }

            int playerId = session.PlayerId.Value;
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                StoredPlayer stored = new PlayerRepository(context).GetById(playerId);
                if (stored == null || stored.IsDeleted || stored.IsBanned || stored.IsGuest)
                {
                    RemoveSession(sessionKey);
                    throw new KeyNotFoundException();
                }

                byte[] picture = null;
                if (!string.IsNullOrWhiteSpace(stored.ProfilePicture))
                {
                    picture = pictureStorage.GetProfileThumbnail(
                        stored.ProfilePicture, SessionAvatarMaximumDimension);
                }

                return new Player
                {
                    PlayerId = stored.IdPlayer,
                    Username = stored.Username,
                    Picture = ProfilePicture.FromStoredContent(picture),
                    Presence = GetPresence(playerId),
                    IsGuest = false
                };
            }
        }

        public static bool RemoveSession(string sessionKey)
        {
            ValidateSessionKey(sessionKey);
            Session session;
            lock (sessionLock)
            {
                if (!sessions.TryGetValue(sessionKey, out session))
                {
                    return false;
                }

                RemoveSessionInternal(session);
            }

            PublishSessionEnded(session);
            return true;
        }

        public static bool RemovePlayerSession(int playerId)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            string sessionKey = FindPlayerSessionKey(playerId);
            return sessionKey != null && RemoveSession(sessionKey);
        }

        // Capture the exact session. A later login must keep its own, different key.
        internal static string FindPlayerSessionKey(int playerId)
        {
            lock (sessionLock)
            {
                return playerSessions.TryGetValue(
                    playerId, out Session session) ? session.Key : null;
            }
        }

        private static Session GetActiveSession(string sessionKey)
        {
            ValidateSessionKey(sessionKey);
            lock (sessionLock)
            {
                return FindActiveSession(sessionKey, Stopwatch.GetTimestamp())
                    ?? throw new KeyNotFoundException();
            }
        }

        private static Session FindActiveSession(string sessionKey, long now)
        {
            if (sessionKey == null || !sessions.TryGetValue(sessionKey, out Session session))
            {
                return null;
            }

            return session.ExpiresAt > now ? session : null;
        }

        private static void ValidateSessionKey(string sessionKey)
        {
            if (sessionKey == null)
            {
                throw new ArgumentNullException(nameof(sessionKey));
            }

            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new ArgumentException(
                    "The session key cannot be empty.",
                    nameof(sessionKey));
            }
        }

        private static void RemoveExpiredSessions(object state)
        {
            if (Interlocked.Exchange(ref cleanupRunning, 1) != 0)
            {
                return;
            }

            try
            {
                List<Session> expired;
                lock (sessionLock)
                {
                    long now = Stopwatch.GetTimestamp();
                    expired = sessions.Values
                        .Where(session => session.ExpiresAt <= now)
                        .ToList();
                    foreach (Session session in expired)
                    {
                        RemoveSessionInternal(session);
                    }
                }

                foreach (Session session in expired)
                {
                    PublishSessionEnded(session);
                }
            }
            finally
            {
                Interlocked.Exchange(ref cleanupRunning, 0);
            }
        }

        private static void PublishSessionEnded(Session session)
        {
            SessionEnded?.Invoke(session.Key);
            if (session.PlayerId.HasValue)
            {
                RegisteredPresenceChanged?.Invoke(session.PlayerId.Value);
            }
            else
            {
                GuestSessionEnded?.Invoke(session.ParticipationId);
            }
        }

        private static void RemoveSessionInternal(Session session)
        {
            sessions.Remove(session.Key);
            playerSessions.Remove(session.ParticipationId);
        }

        private static string GenerateSessionKey()
        {
            byte[] bytes = new byte[SessionKeySizeInBytes];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(bytes);
            }

            return Convert.ToBase64String(bytes);
        }

        private sealed class Session
        {
            public string Key { get; }
            public long ExpiresAt { get; set; }
            public int? PlayerId { get; }
            public GuestSession Guest { get; }

            public int ParticipationId
            {
                get
                {
                    return PlayerId ?? Guest.ParticipationId;
                }
            }

            public Session(string key, long expiresAt, int? playerId, GuestSession guest)
            {
                Key = key;
                ExpiresAt = expiresAt;
                PlayerId = playerId;
                Guest = guest;
            }
        }
    }
}
