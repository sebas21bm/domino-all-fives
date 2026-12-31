using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>
    /// Identifies the rule that prevented a room operation.
    /// </summary>
    [DataContract]
    public enum LobbyIssue
    {
        /// <summary>
        /// No active room matches the supplied identifier.
        /// </summary>
        [EnumMember(Value = "LobbyNotFound")] NotFound,
        /// <summary>
        /// The room cannot accept this operation in its current state.
        /// </summary>
        [EnumMember(Value = "LobbyUnavailable")] Unavailable,
        /// <summary>
        /// All places in the room have been allocated.
        /// </summary>
        [EnumMember(Value = "LobbyFull")] Full,
        /// <summary>
        /// The selected capacity falls outside the supported range.
        /// </summary>
        [EnumMember]
        InvalidPlayerLimit,
        /// <summary>
        /// The selected victory threshold is unsupported.
        /// </summary>
        [EnumMember]
        InvalidTargetPoints,
        /// <summary>
        /// An existing match prevents the participant from joining.
        /// </summary>
        [EnumMember]
        PlayerAlreadyInGame,
        /// <summary>
        /// The participant already occupies a place in a room.
        /// </summary>
        [EnumMember]
        PlayerAlreadyInLobby,
        /// <summary>
        /// The requested operation requires membership in this room.
        /// </summary>
        [EnumMember]
        PlayerNotInLobby,
        /// <summary>
        /// The participant has been excluded from this room.
        /// </summary>
        [EnumMember]
        PlayerExpelled,
        /// <summary>
        /// More participants are required before play can begin.
        /// </summary>
        [EnumMember]
        InsufficientPlayers,
        /// <summary>
        /// The host cannot use expulsion to leave the room.
        /// </summary>
        [EnumMember]
        SelfExpulsionNotAllowed,

        /// <summary>
        /// The room has already transitioned to a match.
        /// </summary>
        [EnumMember]
        AlreadyStarted = 11
    }
}
