using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Defines the possible reasons for a failed login attempt.
    /// </summary>
    [DataContract]
    public enum LoginStatus
    {
        /// <summary>
        /// No login rejection was reported.
        /// </summary>
        [EnumMember]
        None = 0,
        /// <summary>
        /// The supplied identifier and password do not authenticate an account.
        /// </summary>
        [EnumMember]
        InvalidCredentials = 1,
        /// <summary>
        /// An access restriction prevents this account from signing in.
        /// </summary>
        [EnumMember]
        Banned = 2,
        /// <summary>
        /// The server could not complete the authentication request.
        /// </summary>
        [EnumMember]
        ServiceUnavailable = 4
    }
}
