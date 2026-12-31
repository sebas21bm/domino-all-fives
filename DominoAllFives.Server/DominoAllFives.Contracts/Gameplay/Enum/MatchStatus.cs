using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Distinguishes active play from completion or cancellation.
    /// </summary>
    [DataContract]
    public enum MatchStatus
    {
        /// <summary>
        /// Play has started and the match remains active.
        /// </summary>
        [EnumMember]
        InProgress = 0,
        /// <summary>
        /// Play has ended with a final result.
        /// </summary>
        [EnumMember]
        Completed = 1,
        /// <summary>
        /// Play stopped without a normal finish.
        /// </summary>
        [EnumMember]
        Cancelled = 2
    }
}
