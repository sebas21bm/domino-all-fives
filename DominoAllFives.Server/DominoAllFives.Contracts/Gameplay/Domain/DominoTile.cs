using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Describes a tile independently of its orientation on the board.
    /// </summary>
    [DataContract]
    public sealed class DominoTile
    {
        /// <summary>
        /// Distinguishes this tile from others in the current game.
        /// </summary>
        [DataMember]
        public int TileId { get; set; }

        /// <summary>
        /// Pips on the first half before orienting the tile.
        /// </summary>
        [DataMember]
        public int FirstValue { get; set; }

        /// <summary>
        /// Pips on the opposite half before placement.
        /// </summary>
        [DataMember]
        public int SecondValue { get; set; }

        /// <summary>
        /// Effect associated with playing this tile when the rules allow it.
        /// </summary>
        [DataMember]
        public SpecialPower SpecialPower { get; set; }
    }
}
