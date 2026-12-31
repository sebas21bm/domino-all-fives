using System;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Identifies a temporary guest independently of the displayed name.</summary>
    [DataContract]
    public sealed class GuestSession
    {
        /// <summary>
        /// Distinguishes temporary identities independently of their display names.
        /// </summary>
        [DataMember(Order = 1)]
        public Guid GuestId { get; private set; }

        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember(Order = 2)]
        public string Username { get; private set; }

        /// <summary>
        /// Private credential used to authorize requests during this session.
        /// </summary>
        [DataMember(Order = 3)]
        public string SessionKey { get; private set; }

        /// <summary>Negative identifier used only for lobby and match participation.</summary>
        [DataMember(Order = 4)]
        public int ParticipationId { get; private set; }

        public GuestSession(Guid guestId, string username, string sessionKey, int participationId)
        {
            if (participationId >= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(participationId));
            }

            GuestId = guestId;
            Username = username;
            SessionKey = sessionKey;
            ParticipationId = participationId;
        }
    }
}
