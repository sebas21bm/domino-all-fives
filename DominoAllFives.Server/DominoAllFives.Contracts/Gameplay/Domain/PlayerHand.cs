using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Private snapshot intended only for the participant holding these tiles.
    /// </summary>
    [DataContract]
    public sealed class PlayerHand
    {
        /// <summary>
        /// Identifies the match to which this snapshot belongs.
        /// </summary>
        [DataMember]
        public int MatchId { get; set; }

        /// <summary>
        /// Identifies the player associated with this record.
        /// </summary>
        [DataMember]
        public int PlayerId { get; set; }

        /// <summary>
        /// Tiles available to the owner of this hand.
        /// </summary>
        [DataMember]
        public List<DominoTile> Tiles { get; set; }

        /// <summary>
        /// Revision used to reconcile updates for the same match.
        /// </summary>
        [DataMember]
        public long Version { get; set; }
    }
}
