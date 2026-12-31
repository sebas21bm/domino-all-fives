using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Specifies the business rule violations that can reject a chat operation.
    /// </summary>
    [DataContract]
    public enum ChatIssue
    {
        /// <summary>
        /// No text remains to send after validation.
        /// </summary>
        [EnumMember]
        EmptyMessage,
        /// <summary>
        /// The submitted text exceeds the chat length limit.
        /// </summary>
        [EnumMember]
        MessageTooLong,
        /// <summary>
        /// The sender does not belong to the requested conversation.
        /// </summary>
        [EnumMember]
        PlayerNotInChat,
        /// <summary>
        /// The submitted message violates the chat content rules.
        /// </summary>
        [EnumMember]
        ContentNotAllowed
    }
}
