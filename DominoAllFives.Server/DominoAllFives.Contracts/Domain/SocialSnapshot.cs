using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>The viewer's friendships and pending requests.</summary>
    [DataContract]
    public sealed class SocialSnapshot
    {
        [DataMember(Order = 1)]
        public SocialPlayer[] Friends { get; set; }

        [DataMember(Order = 2)]
        public SocialRequest[] Received { get; set; }

        [DataMember(Order = 3)]
        public SocialRequest[] Sent { get; set; }
    }
}
