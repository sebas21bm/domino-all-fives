using System.Runtime.Serialization;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>A player's public identity and relationship to the authenticated viewer.</summary>
    [DataContract]
    public sealed class SocialPlayer
    {
        /// <summary>
        /// Identifies the account targeted by a social action.
        /// </summary>
        [DataMember(Order = 1)]
        public int IdPlayer { get; set; }
        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember(Order = 2)]
        public string Username { get; set; }
        /// <summary>
        /// Thumbnail bytes, null for no picture, or an empty array for an unavailable picture.
        /// </summary>
        [DataMember(Order = 3)]
        public byte[] Picture { get; set; }
        /// <summary>
        /// Indicates whether the player has an active presence.
        /// </summary>
        [DataMember(Order = 4)]
        public bool IsOnline { get; set; }
        /// <summary>
        /// Determines which friendship actions are available.
        /// </summary>
        [DataMember(Order = 5)]
        public SocialRelationship Relationship { get; set; }
        /// <summary>
        /// Identifies the pending request when one exists.
        /// </summary>
        [DataMember(Order = 6)]
        public int? RequestId { get; set; }
    }
}
