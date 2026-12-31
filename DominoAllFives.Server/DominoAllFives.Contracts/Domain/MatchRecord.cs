using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Final result of a match, including only registered participants.</summary>
    [DataContract]
    public sealed class MatchRecord
    {
        /// <summary>
        /// Identifies the match to which this snapshot belongs.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public int MatchId { get; set; }
        /// <summary>
        /// Date and time recorded for the completed match.
        /// </summary>
        [DataMember(Order = 2, IsRequired = true)]
        public DateTime PlayedAt { get; set; }
        /// <summary>
        /// Registered participants whose results appear in history.
        /// </summary>
        [DataMember(Order = 3, IsRequired = true)]
        public List<MatchParticipantRecord> Participants { get; set; } =
            new List<MatchParticipantRecord>();
        /// <summary>
        /// Indicates a guest victory without requiring a permanent guest account.
        /// </summary>
        [DataMember(Order = 4, IsRequired = true)]
        public bool GuestWon { get; set; }
    }
}
