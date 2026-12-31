using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Separates placement scoring from the bonus for closing a round.
    /// </summary>
    [DataContract]
    public sealed class PlayScore
    {
        /// <summary>
        /// Identifies the player associated with this record.
        /// </summary>
        [DataMember]
        public int PlayerId { get; set; }

        /// <summary>
        /// Identifies the round within the match.
        /// </summary>
        [DataMember]
        public int RoundNumber { get; set; }

        /// <summary>
        /// Tile selected for this placement.
        /// </summary>
        [DataMember]
        public DominoTile Tile { get; set; }

        /// <summary>
        /// Branch selected by the player for this move.
        /// </summary>
        [DataMember]
        public BoardEnd PlayedEnd { get; set; }

        /// <summary>
        /// End contributions used to evaluate the multiple of five.
        /// </summary>
        [DataMember]
        public List<int> EndValues { get; set; }

        /// <summary>
        /// Branches restricted by the blocking effect.
        /// </summary>
        [DataMember]
        public List<BoardEnd> BlockedEnds { get; set; }

        /// <summary>
        /// Indicates whether the opening double contributes to the sum.
        /// </summary>
        [DataMember]
        public bool IncludesOpeningDouble { get; set; }

        /// <summary>
        /// Sum evaluated before checking divisibility by five.
        /// </summary>
        [DataMember]
        public int Total { get; set; }

        /// <summary>
        /// Points earned before applying a tile multiplier.
        /// </summary>
        [DataMember]
        public int BasePoints { get; set; }

        /// <summary>
        /// Factor applied to the base points of this play.
        /// </summary>
        [DataMember]
        public int Multiplier { get; set; }

        /// <summary>
        /// Points earned for the placement after applying its multiplier.
        /// </summary>
        [DataMember]
        public int Points { get; set; }

        /// <summary>
        /// Additional points awarded for finishing the round.
        /// </summary>
        [DataMember]
        public int RoundPoints { get; set; }
    }
}
