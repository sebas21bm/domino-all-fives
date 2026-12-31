using System.Runtime.Serialization;

using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents a chat message exchanged within a lobby or match context.
    /// </summary>
    [DataContract]
    public sealed class ChatMessage
    {
        /// <summary>
        /// Orders messages for delivery and recovery after reconnection.
        /// </summary>
        [DataMember]
        public int SequenceNumber { get; set; }

        /// <summary>
        /// Identifies the lobby or match to which this message belongs.
        /// </summary>
        [DataMember]
        public int ContextId { get; set; }

        /// <summary>
        /// Selects the conversation associated with the context identifier.
        /// </summary>
        [DataMember]
        public ChatScope Scope { get; set; }

        /// <summary>
        /// Identifies the participant who submitted the message.
        /// </summary>
        [DataMember]
        public int SenderId { get; set; }

        /// <summary>
        /// Name displayed beside the delivered message.
        /// </summary>
        [DataMember]
        public string SenderUsername { get; set; }

        /// <summary>
        /// Text delivered to participants in the conversation.
        /// </summary>
        [DataMember]
        public string Content { get; set; }
    }
}
