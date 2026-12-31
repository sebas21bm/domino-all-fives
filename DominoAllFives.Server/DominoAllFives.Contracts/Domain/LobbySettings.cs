using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Specifies the capacity and victory threshold selected by the host.
    /// </summary>
    [DataContract]
    public sealed class LobbySettings
    {
        /// <summary>
        /// Maximum number of participants including the host.
        /// </summary>
        [DataMember]
        public int MaxPlayers { get; set; }

        /// <summary>
        /// Score required to win the match.
        /// </summary>
        [DataMember]
        public int TargetPoints { get; set; }
    }
}
