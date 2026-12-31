using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Public score and hand size without disclosing tile identities.
    /// </summary>
    [DataContract]
    public sealed class PlayerScore
    {
        /// <summary>
        /// Identifies the player associated with this record.
        /// </summary>
        [DataMember]
        public int PlayerId { get; set; }

        /// <summary>
        /// Accumulated match score for this participant.
        /// </summary>
        [DataMember]
        public int Points { get; set; }

        /// <summary>
        /// Number of tiles left in this participant's hand.
        /// </summary>
        [DataMember]
        public int TileCount { get; set; }
    }
}
