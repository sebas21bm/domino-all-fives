using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Records the final layout and scoring of a completed round.
    /// </summary>
    [DataContract]
    public sealed class RoundResult
    {
        /// <summary>
        /// Identifies the round within the match.
        /// </summary>
        [DataMember]
        public int RoundNumber { get; set; }

        /// <summary>
        /// Identifies the player credited with the round.
        /// </summary>
        [DataMember]
        public int? WinnerId { get; set; }

        /// <summary>
        /// Bonus awarded at the end of the round.
        /// </summary>
        [DataMember]
        public int AwardedPoints { get; set; }

        /// <summary>
        /// Point totals for participants at this stage of play.
        /// </summary>
        [DataMember]
        public List<PlayerScore> Scores { get; set; }

        /// <summary>
        /// Tiles disclosed to participants after the round ends.
        /// </summary>
        [DataMember]
        public List<PlayerHand> RevealedHands { get; set; }

        /// <summary>
        /// Final layout preserved for the round summary.
        /// </summary>
        [DataMember]
        public PublicBoard ClosedBoard { get; set; }

        /// <summary>
        /// Revision used to reconcile updates for the same match.
        /// </summary>
        [DataMember]
        public long Version { get; set; }
    }
}
