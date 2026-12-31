using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Identifies a branch relative to the opening tile.
    /// </summary>
    [DataContract]
    public enum BoardEnd
    {
        /// <summary>
        /// Branch extending to the left of the opening tile.
        /// </summary>
        [EnumMember]
        Left = 0,
        /// <summary>
        /// Branch extending to the right of the opening tile.
        /// </summary>
        [EnumMember]
        Right = 1,
        /// <summary>
        /// Upper branch of the opening double.
        /// </summary>
        [EnumMember]
        Top = 2,
        /// <summary>
        /// Lower branch of the opening double.
        /// </summary>
        [EnumMember]
        Bottom = 3
    }
}
