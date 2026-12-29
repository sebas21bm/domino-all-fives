using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Final result of a match, including only registered participants.</summary>
    [DataContract]
    public sealed class MatchRecord
    {
        [DataMember(Order = 1, IsRequired = true)]
        public int MatchId { get; set; }

        [DataMember(Order = 2, IsRequired = true)]
        public DateTime PlayedAt { get; set; }

        [DataMember(Order = 3, IsRequired = true)]
        public List<MatchParticipantRecord> Participants { get; set; } = new List<MatchParticipantRecord>();

        [DataMember(Order = 4, IsRequired = true)]
        public bool GuestWon { get; set; }
    }
}
