using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Communicates the terminal state and persistence outcome to participants.
    /// </summary>
    [DataContract]
    public sealed class MatchResult
    {
        /// <summary>
        /// Identifies the match to which this snapshot belongs.
        /// </summary>
        [DataMember]
        public int MatchId { get; set; }

        /// <summary>
        /// Point totals for participants at this stage of play.
        /// </summary>
        [DataMember]
        public List<PlayerScore> Scores { get; set; }

        /// <summary>
        /// Identifies the participants awarded the victory.
        /// </summary>
        [DataMember]
        public List<int> WinnerIds { get; set; }

        /// <summary>
        /// Determines whether play can continue.
        /// </summary>
        [DataMember]
        public MatchStatus Phase { get; set; }

        /// <summary>
        /// Revision used to reconcile updates for the same match.
        /// </summary>
        [DataMember]
        public long Version { get; set; }

        /// <summary>
        /// Indicates whether recording the result has been confirmed.
        /// </summary>
        [DataMember]
        public MatchSaveStatus SaveStatus { get; set; }
    }
}
