using System;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>A pending request belonging to the authenticated viewer.</summary>
    [DataContract]
    public sealed class SocialRequest
    {
        [DataMember(Order = 1)]
        public int IdRequest { get; set; }

        [DataMember(Order = 2)]
        public SocialPlayer Player { get; set; }

        [DataMember(Order = 3)]
        public DateTime Timestamp { get; set; }
    }
}
