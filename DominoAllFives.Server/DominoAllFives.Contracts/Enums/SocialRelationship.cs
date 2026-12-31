using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>A relationship as seen by the authenticated viewer.</summary>
    [DataContract]
    public enum SocialRelationship
    {
        /// <summary>
        /// No pending request or friendship links the two accounts.
        /// </summary>
        [EnumMember] None,
        /// <summary>
        /// The accounts share a confirmed friendship.
        /// </summary>
        [EnumMember] Friends,
        /// <summary>
        /// The current player is waiting for a response.
        /// </summary>
        [EnumMember] Outgoing,
        /// <summary>
        /// The current player can respond to the pending request.
        /// </summary>
        [EnumMember] Incoming
    }
}
