using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Public snapshot shared by participants without exposing their private hands.
    /// </summary>
    [DataContract]
    public sealed class MatchView
    {
        /// <summary>
        /// Identifies the match to which this snapshot belongs.
        /// </summary>
        [DataMember]
        public int MatchId { get; set; }

        /// <summary>
        /// Tile layout and exposed ends visible to all participants.
        /// </summary>
        [DataMember]
        public PublicBoard Board { get; set; }

        /// <summary>
        /// Participant entitled to act when a turn is available.
        /// </summary>
        [DataMember]
        public int? CurrentPlayerId { get; set; }

        /// <summary>
        /// Point totals for participants at this stage of play.
        /// </summary>
        [DataMember]
        public List<PlayerScore> Scores { get; set; }

        /// <summary>
        /// Determines whether play can continue.
        /// </summary>
        [DataMember]
        public MatchStatus Phase { get; set; }

        /// <summary>
        /// Revision used to reconcile updates for the same match.
        /// </summary>
        [DataMember]
        public long Version { get; set; }

        /// <summary>
        /// Number of tiles remaining in the draw pile.
        /// </summary>
        [DataMember]
        public int StockCount { get; set; }

        /// <summary>
        /// Identifies the round within the match.
        /// </summary>
        [DataMember]
        public int RoundNumber { get; set; }

        /// <summary>
        /// Most recent round summary available to the client.
        /// </summary>
        [DataMember]
        public RoundResult LastRound { get; set; }

        /// <summary>
        /// Identifies the tile required to start play when applicable.
        /// </summary>
        [DataMember]
        public int OpeningTileId { get; set; }

        /// <summary>
        /// Scoring breakdown of the most recent placement.
        /// </summary>
        [DataMember]
        public PlayScore LastPlay { get; set; }

        /// <summary>
        /// Most recent draw or pass notice available for display.
        /// </summary>
        [DataMember]
        public TurnActionNotice LastTurnAction { get; set; }

        /// <summary>
        /// Final outcome when play has ended.
        /// </summary>
        [DataMember]
        public MatchResult Result { get; set; }
    }
}
