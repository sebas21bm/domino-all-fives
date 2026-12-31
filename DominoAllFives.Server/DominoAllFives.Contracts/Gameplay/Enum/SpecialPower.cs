using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Identifies the optional effect carried by a tile.
    /// </summary>
    [DataContract]
    public enum SpecialPower
    {
        /// <summary>
        /// The tile uses ordinary placement and scoring rules.
        /// </summary>
        [EnumMember]
        None = 0,
        /// <summary>
        /// Multiplies eligible placement points by two.
        /// </summary>
        [EnumMember]
        DoublePoints = 1,
        /// <summary>
        /// Restricts use of a board end according to the special tile rules.
        /// </summary>
        [EnumMember]
        Block = 2
    }
}
