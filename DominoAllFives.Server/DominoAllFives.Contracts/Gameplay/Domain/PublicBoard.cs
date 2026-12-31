using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Shared layout used to display the current round.
    /// </summary>
    [DataContract]
    public sealed class PublicBoard
    {
        /// <summary>
        /// Placements used to reconstruct the visible layout.
        /// </summary>
        [DataMember]
        public List<PlacedTile> Tiles { get; set; }

        /// <summary>
        /// Branches exposed by the current layout.
        /// </summary>
        [DataMember]
        public List<PublicEnd> Ends { get; set; }
    }
}
