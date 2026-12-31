using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents a pending in-game invitation to an active waiting lobby.
    /// </summary>
    [DataContract]
    public sealed class LobbyInvitation
    {
        [DataMember]
        public string LobbyCode { get; set; }

        [DataMember]
        public string SenderUsername { get; set; }

        [DataMember]
        public byte[] SenderPicture { get; set; }
    }
}