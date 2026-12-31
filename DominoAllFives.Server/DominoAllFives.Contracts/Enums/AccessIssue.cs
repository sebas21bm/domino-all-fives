using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Explains why a remote operation cannot be authorized.
    /// </summary>
    [DataContract]
    public enum AccessIssue
    {
        /// <summary>
        /// The operation requires a valid active session.
        /// </summary>
        [EnumMember]
        SessionRequired,
        /// <summary>
        /// A temporary guest identity cannot perform this operation.
        /// </summary>
        [EnumMember]
        RegisteredAccountRequired,
        /// <summary>
        /// The session lacks permission for the requested resource.
        /// </summary>
        [EnumMember]
        PermissionDenied
    }
}
