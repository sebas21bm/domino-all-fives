using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>Result of persisting a completed match, independent of its gameplay phase.</summary>
    [DataContract]
    public enum MatchSaveStatus
    {
        /// <summary>
        /// This outcome does not require persistence.
        /// </summary>
        [EnumMember]
        NotApplicable,
        /// <summary>
        /// A definitive storage outcome is still outstanding.
        /// </summary>
        [EnumMember]
        Pending,
        /// <summary>
        /// The server confirmed the recorded result.
        /// </summary>
        [EnumMember]
        Saved,
        /// <summary>
        /// The server determined that persistence failed.
        /// </summary>
        [EnumMember]
        Failed,
        /// <summary>
        /// The server cannot determine whether the write completed.
        /// </summary>
        [EnumMember]
        Unconfirmed,
        /// <summary>
        /// The supplied result cannot be recorded as a valid match.
        /// </summary>
        [EnumMember]
        InvalidResult
    }
}
