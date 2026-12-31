using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Identifies the account rule that rejected a service operation.
    /// </summary>
    [DataContract]
    public enum AccountIssue
    {
        /// <summary>
        /// The supplied identifier and password do not authenticate an account.
        /// </summary>
        [EnumMember]
        InvalidCredentials,

        /// <summary>
        /// An access restriction prevents this account from signing in.
        /// </summary>
        [EnumMember]
        Banned,

        /// <summary>
        /// The requested account could not be located.
        /// </summary>
        [EnumMember]
        PlayerNotFound = 3,

        /// <summary>
        /// The supplied password does not match the current credential.
        /// </summary>
        [EnumMember]
        IncorrectCurrentPassword,

        /// <summary>
        /// The proposed password fails the account policy.
        /// </summary>
        [EnumMember]
        InvalidPassword,

        /// <summary>
        /// The proposed password matches the current credential.
        /// </summary>
        [EnumMember]
        PasswordUnchanged,

        /// <summary>
        /// The requested language is unavailable for this account.
        /// </summary>
        [EnumMember]
        UnsupportedLanguage,

        /// <summary>
        /// The proposed address already belongs to this account.
        /// </summary>
        [EnumMember]
        EmailUnchanged,

        /// <summary>
        /// An existing session prevents a second sign-in.
        /// </summary>
        [EnumMember]
        ActiveSession = 9,

        /// <summary>
        /// The account must wait before another sign-in attempt.
        /// </summary>
        [EnumMember]
        LoginTemporarilyBlocked = 10,

        /// <summary>
        /// The supplied credential no longer authorizes account changes.
        /// </summary>
        [EnumMember]
        InvalidSession = 11,

        /// <summary>
        /// The operation requires a registered player.
        /// </summary>
        [EnumMember]
        GuestNotAllowed = 12,

        /// <summary>
        /// The account cannot use the password recovery flow.
        /// </summary>
        [EnumMember]
        RecoveryUnavailable = 13
    }
}
