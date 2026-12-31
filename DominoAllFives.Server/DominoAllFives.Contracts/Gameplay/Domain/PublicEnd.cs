using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Describes matching, scoring and availability for one board branch.
    /// </summary>
    [DataContract]
    public sealed class PublicEnd
    {
        /// <summary>
        /// Direction of the branch on the board.
        /// </summary>
        [DataMember]
        public BoardEnd End { get; set; }

        /// <summary>
        /// Pip value required to connect another tile.
        /// </summary>
        [DataMember]
        public int Value { get; set; }

        /// <summary>
        /// Contribution of this branch to the scoring calculation.
        /// </summary>
        [DataMember]
        public int ScoreValue { get; set; }

        /// <summary>
        /// Indicates that a special effect restricts use of this branch.
        /// </summary>
        [DataMember]
        public bool IsBlocked { get; set; }

        /// <summary>
        /// Indicates an end associated with the opening placement.
        /// </summary>
        [DataMember]
        public bool IsOpeningEnd { get; set; }
    }
}
