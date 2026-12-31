using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Describes a rejected match request without exposing server details.
    /// </summary>
    [DataContract]
    public enum MatchIssue
    {
        /// <summary>
        /// No match is available for this identifier.
        /// </summary>
        [EnumMember]
        MatchNotFound = 0,
        /// <summary>
        /// The current phase does not accept moves.
        /// </summary>
        [EnumMember]
        MatchNotInProgress = 1,
        /// <summary>
        /// The command refers to an outdated snapshot.
        /// </summary>
        [EnumMember]
        StaleVersion = 2,
        /// <summary>
        /// Another participant holds the turn.
        /// </summary>
        [EnumMember]
        NotPlayersTurn = 3,
        /// <summary>
        /// The proposed tile is unavailable in this player's hand.
        /// </summary>
        [EnumMember]
        TileNotOwned = 4,
        /// <summary>
        /// The tile cannot be connected at the requested end.
        /// </summary>
        [EnumMember]
        InvalidPlacement = 5,
        /// <summary>
        /// The current position does not permit passing.
        /// </summary>
        [EnumMember]
        PassNotAllowed = 6,
        /// <summary>
        /// The current position does not permit drawing from the stock.
        /// </summary>
        [EnumMember]
        DrawNotAllowed = 7,
        /// <summary>
        /// The caller has no place in this match.
        /// </summary>
        [EnumMember]
        PlayerNotInMatch = 8,
        /// <summary>
        /// The round must begin with the designated tile.
        /// </summary>
        [EnumMember]
        OpeningTileRequired = 9
    }
}
