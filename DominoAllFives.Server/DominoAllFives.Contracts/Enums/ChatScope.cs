using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Identifies the operational scope where a chat conversation takes place.
    /// </summary>
    [DataContract]
    public enum ChatScope
    {
        /// <summary>
        /// Routes the message to the waiting room.
        /// </summary>
        [EnumMember]
        Lobby,
        /// <summary>
        /// Routes the message to the active match.
        /// </summary>
        [EnumMember]
        Match
    }
}
