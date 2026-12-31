using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Completed matches of the authenticated player.</summary>
    [DataContract]
    public sealed class MatchHistory
    {
        /// <summary>
        /// Completed matches returned by this history query.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public List<MatchRecord> Matches { get; set; } = new List<MatchRecord>();
    }
}
