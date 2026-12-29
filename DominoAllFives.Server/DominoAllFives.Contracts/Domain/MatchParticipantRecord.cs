using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>Current account name and final score and position, including ties.</summary>
    [DataContract]
    public sealed class MatchParticipantRecord
    {
        [DataMember(Order = 1, IsRequired = true)]
        public string Username { get; set; }

        [DataMember(Order = 2, IsRequired = true)]
        public int Score { get; set; }

        [DataMember(Order = 3, IsRequired = true)]
        public int Position { get; set; }
    }
}
