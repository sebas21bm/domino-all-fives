using System.Runtime.Serialization;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>A player's public identity and relationship to the authenticated viewer.</summary>
    [DataContract]
    public sealed class SocialPlayer
    {
        [DataMember(Order = 1)]
        public int IdPlayer { get; set; }

        [DataMember(Order = 2)]
        public string Username { get; set; }

        [DataMember(Order = 3)]
        public byte[] Picture { get; set; }

        [DataMember(Order = 4)]
        public bool IsOnline { get; set; }

        [DataMember(Order = 5)]
        public SocialRelationship Relationship { get; set; }

        [DataMember(Order = 6)]
        public int? RequestId { get; set; }
    }
}
