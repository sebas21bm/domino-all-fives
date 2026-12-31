using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>The viewer's friendships and pending requests.</summary>
    [DataContract]
    public sealed class SocialSnapshot
    {
        /// <summary>
        /// Accounts with an established friendship.
        /// </summary>
        [DataMember(Order = 1)]
        public SocialPlayer[] Friends { get; set; }

        /// <summary>
        /// Pending requests awaiting the current player's decision.
        /// </summary>
        [DataMember(Order = 2)]
        public SocialRequest[] Received { get; set; }

        /// <summary>
        /// Outgoing requests that the current player can cancel.
        /// </summary>
        [DataMember(Order = 3)]
        public SocialRequest[] Sent { get; set; }
    }
}
