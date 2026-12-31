using System;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>A pending request belonging to the authenticated viewer.</summary>
    [DataContract]
    public sealed class SocialRequest
    {
        /// <summary>
        /// Identifies the request to accept, reject or cancel.
        /// </summary>
        [DataMember(Order = 1)]
        public int IdRequest { get; set; }

        /// <summary>
        /// Account on the opposite side of this request.
        /// </summary>
        [DataMember(Order = 2)]
        public SocialPlayer Player { get; set; }

        /// <summary>
        /// Time recorded when the friendship request was created.
        /// </summary>
        [DataMember(Order = 3)]
        public DateTime Timestamp { get; set; }
    }
}
