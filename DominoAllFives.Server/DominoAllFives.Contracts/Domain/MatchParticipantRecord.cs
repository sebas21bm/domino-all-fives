using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Current account name and final score and position, including ties.</summary>
    [DataContract]
    public sealed class MatchParticipantRecord
    {
        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public string Username { get; set; }

        /// <summary>
        /// Final points recorded for this participant.
        /// </summary>
        [DataMember(Order = 2, IsRequired = true)]
        public int Score { get; set; }

        /// <summary>
        /// Placement recorded at the end of the match.
        /// </summary>
        [DataMember(Order = 3, IsRequired = true)]
        public int Position { get; set; }
    }
}
