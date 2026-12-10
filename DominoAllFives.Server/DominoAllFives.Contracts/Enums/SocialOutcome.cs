using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>The result of applying a social operation.</summary>
    [DataContract]
    public enum SocialOutcome
    {
        [EnumMember] Success,
        [EnumMember] PlayerUnavailable,
        [EnumMember] CannotAddSelf,
        [EnumMember] AlreadyFriends,
        [EnumMember] RequestAlreadyPending,
        [EnumMember] IncomingRequestPending,
        [EnumMember] FriendLimitReached,
        [EnumMember] OutgoingRequestLimitReached,
        [EnumMember] RequestUnavailable,
        [EnumMember] FriendshipUnavailable,
        [EnumMember] InvalidSearch
    }
}
