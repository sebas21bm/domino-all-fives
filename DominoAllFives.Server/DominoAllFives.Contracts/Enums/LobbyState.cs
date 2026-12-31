using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Tracks the transition from waiting room to active play or closure.
    /// </summary>
    [DataContract]
    public enum LobbyState
    {
        /// <summary>
        /// The room is waiting for the host to start play.
        /// </summary>
        [EnumMember]
        Waiting,
        /// <summary>
        /// Participants are transitioning to the match.
        /// </summary>
        [EnumMember]
        Starting,
        /// <summary>
        /// Play has started and the match remains active.
        /// </summary>
        [EnumMember]
        InProgress,
        /// <summary>
        /// The room no longer accepts participants.
        /// </summary>
        [EnumMember]
        Closed
    }
}
