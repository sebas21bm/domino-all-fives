using System;

namespace DominoAllFives.Client.WPF.Models
{
    public class PlayerSession
    {
        public int? PlayerId { get; private set; }
        public int? ParticipationId { get; private set; }
        public Guid? GuestId { get; private set; }
        public string Username { get; private set; }
        public string PreferredLanguageId { get; private set; }
        public string SessionKey { get; private set; }

        public bool IsAuthenticated
        {
            get
            {
                return PlayerId.HasValue;
            }
        }

        public bool HasServerSession
        {
            get
            {
                return !string.IsNullOrWhiteSpace(SessionKey);
            }
        }

        public bool HasAccountSession
        {
            get
            {
                return IsAuthenticated && HasServerSession;
            }
        }

        public bool IsGuest
        {
            get
            {
                return GuestId.HasValue;
            }
        }

        internal event Action SessionChanged;

        public void Start(int playerId, string username)
        {
            Start(playerId, username, null);
        }

        public void Start(int playerId, string username, string preferredLanguageId)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException(null, nameof(username));
            }

            PlayerId = playerId;
            ParticipationId = playerId;
            GuestId = null;
            Username = username;
            PreferredLanguageId = preferredLanguageId;
            SessionKey = null;
            SessionChanged?.Invoke();
        }

        public void Start(
            int playerId,
            string username,
            string preferredLanguageId,
            string sessionKey)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException(null, nameof(username));
            }

            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new ArgumentException(null, nameof(sessionKey));
            }

            PlayerId = playerId;
            ParticipationId = playerId;
            GuestId = null;
            Username = username;
            PreferredLanguageId = preferredLanguageId;
            SessionKey = sessionKey;
            SessionChanged?.Invoke();
        }

        public void StartGuest(Guid guestId,
            string username, string sessionKey, int participationId)
        {
            if (guestId == Guid.Empty)
            {
                throw new ArgumentException(null, nameof(guestId));
            }

            if (participationId >= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(participationId));
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException(null, nameof(username));
            }

            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new ArgumentException(null, nameof(sessionKey));
            }

            PlayerId = null;
            ParticipationId = participationId;
            GuestId = guestId;
            Username = username;
            PreferredLanguageId = null;
            SessionKey = sessionKey;
            SessionChanged?.Invoke();
        }

        public void UpdatePreferredLanguage(string preferredLanguageId)
        {
            PreferredLanguageId = preferredLanguageId;
        }

        public void UpdateUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException(null, nameof(username));
            }

            Username = username;
        }

        public void Clear()
        {
            PlayerId = null;
            ParticipationId = null;
            GuestId = null;
            Username = null;
            PreferredLanguageId = null;
            SessionKey = null;
            SessionChanged?.Invoke();
        }
    }
}
