using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>Result of persisting a completed match, independent of its gameplay phase.</summary>
    [DataContract]
    public enum MatchSaveStatus
    {
        [EnumMember]
        NotApplicable,
        [EnumMember]
        Pending,
        [EnumMember]
        Saved,
        [EnumMember]
        Failed,
        [EnumMember]
        Unconfirmed,
        [EnumMember]
        InvalidResult
    }
}
