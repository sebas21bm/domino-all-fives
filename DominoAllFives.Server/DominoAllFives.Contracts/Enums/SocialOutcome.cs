using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>The result of applying a social operation.</summary>
    [DataContract]
    public enum SocialOutcome
    {
        /// <summary>
        /// The requested social operation completed.
        /// </summary>
        [EnumMember] Success,
        /// <summary>
        /// The target player cannot participate in this action.
        /// </summary>
        [EnumMember] PlayerUnavailable,
        /// <summary>
        /// Players cannot send friendship requests to themselves.
        /// </summary>
        [EnumMember] CannotAddSelf,
        /// <summary>
        /// The two players already have an established friendship.
        /// </summary>
        [EnumMember] AlreadyFriends,
        /// <summary>
        /// An outgoing request already exists for this pair.
        /// </summary>
        [EnumMember] RequestAlreadyPending,
        /// <summary>
        /// The other player has already sent a request.
        /// </summary>
        [EnumMember] IncomingRequestPending,
        /// <summary>
        /// The friendship would exceed the allowed number of friends.
        /// </summary>
        [EnumMember] FriendLimitReached,
        /// <summary>
        /// The sender must resolve pending requests before sending more.
        /// </summary>
        [EnumMember] OutgoingRequestLimitReached,
        /// <summary>
        /// The pending request can no longer be acted on.
        /// </summary>
        [EnumMember] RequestUnavailable,
        /// <summary>
        /// The friendship no longer exists for this action.
        /// </summary>
        [EnumMember] FriendshipUnavailable,
        /// <summary>
        /// The search text does not satisfy the lookup rules.
        /// </summary>
        [EnumMember] InvalidSearch
    }
}
