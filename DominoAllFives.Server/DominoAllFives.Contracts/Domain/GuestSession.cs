using System;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Identifies a temporary guest independently of the displayed name.</summary>
    [DataContract]
    public sealed class GuestSession
    {
        [DataMember(Order = 1)]
        public Guid GuestId { get; private set; }

        [DataMember(Order = 2)]
        public string Username { get; private set; }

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
