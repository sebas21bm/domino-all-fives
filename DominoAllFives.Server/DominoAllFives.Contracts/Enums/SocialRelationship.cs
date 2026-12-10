using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>A relationship as seen by the authenticated viewer.</summary>
    [DataContract]
    public enum SocialRelationship
    {
        [EnumMember] None,
        [EnumMember] Friends,
        [EnumMember] Outgoing,
        [EnumMember] Incoming
    }
}
