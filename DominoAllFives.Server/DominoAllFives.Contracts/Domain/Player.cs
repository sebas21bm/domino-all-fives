using System.Runtime.Serialization;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents a participant in the room, including temporary guests.
    /// </summary>
    [DataContract]
    public sealed class Player
    {
        /// <summary>
        /// Identifies the player associated with this record.
        /// </summary>
        [DataMember]
        public int PlayerId { get; set; }

        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember]
        public string Username { get; set; }

        /// <summary>
        /// Profile photograph supplied for display when available.
        /// </summary>
        [DataMember]
        public ProfilePicture Picture { get; set; }

        /// <summary>
        /// Availability reported to players who can see this participant.
        /// </summary>
        [DataMember]
        public PlayerPresence Presence { get; set; }

        /// <summary>
        /// Distinguishes temporary participants from registered accounts.
        /// </summary>
        [DataMember]
        public bool IsGuest { get; set; }
    }
}
