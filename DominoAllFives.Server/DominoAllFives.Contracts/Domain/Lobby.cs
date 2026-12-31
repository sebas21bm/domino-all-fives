using System.Collections.Generic;
using System.Runtime.Serialization;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Describes the participants, access rules and state of a waiting room.
    /// </summary>
    [DataContract]
    public sealed class Lobby
    {
        /// <summary>
        /// Internal identifier used to route operations to this room.
        /// </summary>
        [DataMember]
        public int LobbyId { get; set; }

        /// <summary>
        /// Code that players enter to join the room.
        /// </summary>
        [DataMember]
        public string LobbyCode { get; set; }

        /// <summary>
        /// Participant responsible for managing the room.
        /// </summary>
        [DataMember]
        public Player Host { get; set; }

        /// <summary>
        /// Players occupying a place in this room.
        /// </summary>
        [DataMember]
        public List<Player> Participants { get; set; }

        /// <summary>
        /// Participants excluded from rejoining this room.
        /// </summary>
        [DataMember]
        public List<Player> KickedPlayers { get; set; }

        /// <summary>
        /// Limits selected by the host before play begins.
        /// </summary>
        [DataMember]
        public LobbySettings Settings { get; set; }

        /// <summary>
        /// Determines which room operations remain available.
        /// </summary>
        [DataMember]
        public LobbyState State { get; set; }
    }
}
