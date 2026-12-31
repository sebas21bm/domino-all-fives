using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Describes a player's availability for social interactions.
    /// </summary>
    [DataContract]
    public enum PlayerPresence
    {
        /// <summary>
        /// The player is connected outside a match.
        /// </summary>
        [EnumMember]
        Online,
        /// <summary>
        /// The player has no active presence.
        /// </summary>
        [EnumMember]
        Offline,
        /// <summary>
        /// The player is participating in a match.
        /// </summary>
        [EnumMember]
        InGame
    }
}
