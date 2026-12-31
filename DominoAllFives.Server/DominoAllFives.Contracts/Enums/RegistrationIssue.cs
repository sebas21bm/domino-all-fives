using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>Identifies expected registration rejections at the remote boundary.</summary>
    [DataContract]
    public enum RegistrationIssue
    {
        /// <summary>
        /// The submitted account details are incomplete or inconsistent.
        /// </summary>
        [EnumMember]
        InvalidRegistrationData,
        /// <summary>
        /// The display name does not satisfy the naming rules.
        /// </summary>
        [EnumMember]
        InvalidUsername,
        /// <summary>
        /// The submitted address fails email validation.
        /// </summary>
        [EnumMember]
        InvalidEmail,
        /// <summary>
        /// The proposed password fails the account policy.
        /// </summary>
        [EnumMember]
        InvalidPassword,
        /// <summary>
        /// Another account has reserved the requested name.
        /// </summary>
        [EnumMember]
        UsernameAlreadyExists,
        /// <summary>
        /// Another account is associated with the submitted address.
        /// </summary>
        [EnumMember]
        EmailAlreadyExists,
        /// <summary>
        /// Proof of email ownership is required to continue.
        /// </summary>
        [EnumMember]
        VerificationRequired,
        /// <summary>
        /// The code does not match the active challenge.
        /// </summary>
        [EnumMember]
        VerificationIncorrect,
        /// <summary>
        /// The validity period ended before verification completed.
        /// </summary>
        [EnumMember]
        VerificationExpired,
        /// <summary>
        /// The challenge has reached its allowed number of attempts.
        /// </summary>
        [EnumMember]
        VerificationAttemptsExhausted,
        /// <summary>
        /// No usable challenge is available for this request.
        /// </summary>
        [EnumMember]
        VerificationUnavailable,
        /// <summary>
        /// The resend interval has not elapsed.
        /// </summary>
        [EnumMember]
        VerificationWait,
        /// <summary>
        /// The delivery service could not send the verification message.
        /// </summary>
        [EnumMember]
        VerificationMailUnavailable,
        /// <summary>
        /// The mail service rejected the delivery request.
        /// </summary>
        [EnumMember]
        VerificationMailRejected,
        /// <summary>
        /// The server could not confirm acceptance of the message.
        /// </summary>
        [EnumMember]
        VerificationMailUncertain
    }
}
