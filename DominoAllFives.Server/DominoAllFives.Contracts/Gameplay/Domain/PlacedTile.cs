using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Describes how a tile was attached to the public layout.
    /// </summary>
    [DataContract]
    public sealed class PlacedTile
    {
        /// <summary>
        /// Tile selected for this placement.
        /// </summary>
        [DataMember]
        public DominoTile Tile { get; set; }

        /// <summary>
        /// Direction of the branch on the board.
        /// </summary>
        [DataMember]
        public BoardEnd End { get; set; }

        /// <summary>
        /// Pip value matched against the previous end.
        /// </summary>
        [DataMember]
        public int ConnectingValue { get; set; }

        /// <summary>
        /// Pip value facing away from the connection.
        /// </summary>
        [DataMember]
        public int ExposedValue { get; set; }
    }
}
