using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents an eligible friend that the host can invite to the active lobby.
    /// </summary>
    [DataContract]
    public sealed class InvitableFriend
    {
        [DataMember]
        public int PlayerId { get; set; }

        [DataMember]
        public string Username { get; set; }

        [DataMember]
        public byte[] Picture { get; set; }

        [DataMember]
        public bool IsOnline { get; set; }

        [DataMember]
        public bool IsInvited { get; set; }
    }
}