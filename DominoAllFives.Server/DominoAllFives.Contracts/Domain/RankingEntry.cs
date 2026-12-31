using System;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents a server-assigned ordinal position and the corresponding public player data.
    /// </summary>
    [DataContract]
    public sealed class RankingEntry
    {
        /// <summary>
        /// Position assigned by the leaderboard ordering rules.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public int Rank { get; private set; }

        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember(Order = 2, IsRequired = true)]
        public string Username { get; private set; }

        /// <summary>
        /// Number of recorded victories credited to this account.
        /// </summary>
        [DataMember(Order = 3, IsRequired = true)]
        public int GamesWon { get; private set; }

        /// <summary>
        /// Profile photograph supplied for display when available.
        /// </summary>
        [DataMember(Order = 4, IsRequired = true)]
        public ProfilePicture Picture { get; private set; }

        private RankingEntry()
        {
        }

        /// <summary>
        /// Captures an entry without recalculating server ordering or tie rules.
        /// </summary>
        /// <param name = "rank">The server-assigned ordinal position.</param>
        /// <param name = "username">The stored username.</param>
        /// <param name = "gamesWon">The stored victory count.</param>
        /// <param name = "picture">The optional content snapshot.</param>
        /// <returns>A read-only ranking entry.</returns>
        public static RankingEntry FromRankedPlayer(
            int rank,
            string username,
            int gamesWon,
            ProfilePicture picture)
        {
            return new RankingEntry
            {
                Rank = rank,
                Username = username,
                GamesWon = gamesWon,
                Picture = picture ?? throw new ArgumentNullException(nameof(picture))
            };
        }
    }
}
