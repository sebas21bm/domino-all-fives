using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Identifies the account rule that rejected a service operation.
    /// </summary>
    [DataContract]
    public enum AccountIssue
    {
        [EnumMember]
        InvalidCredentials,

        [EnumMember]
        Banned,

        [EnumMember]
        PlayerNotFound = 3,

        [EnumMember]
        IncorrectCurrentPassword,

        [EnumMember]
        InvalidPassword,

        [EnumMember]
        PasswordUnchanged,

        [EnumMember]
        UnsupportedLanguage,

        [EnumMember]
        EmailUnchanged,

        [EnumMember]
        ActiveSession = 9,

        [EnumMember]
        LoginTemporarilyBlocked = 10,

        [EnumMember]
        InvalidSession = 11,

        [EnumMember]
        GuestNotAllowed = 12,

        [EnumMember]
        RecoveryUnavailable = 13
    }
}
