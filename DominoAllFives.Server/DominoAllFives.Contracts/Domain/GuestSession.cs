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

        public GuestSession(Guid guestId, string username, string sessionKey)
        {
            GuestId = guestId;
            Username = username;
            SessionKey = sessionKey;
        }
    }
}
