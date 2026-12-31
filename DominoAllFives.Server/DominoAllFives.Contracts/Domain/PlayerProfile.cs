using System;
using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Composes the public identity, statistics and optional picture of a player.
    /// </summary>
    [DataContract]
    public sealed class PlayerProfile
    {
        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public string Username { get; private set; }
        /// <summary>
        /// Cumulative results for the registered player.
        /// </summary>
        [DataMember(Order = 2, IsRequired = true)]
        public PlayerStatistics Statistics { get; private set; }
        /// <summary>
        /// Profile photograph supplied for display when available.
        /// </summary>
        [DataMember(Order = 3, IsRequired = true)]
        public ProfilePicture Picture { get; private set; }

        private PlayerProfile()
        {
        }

        /// <summary>
        /// Composes a profile from server-reconstructed domain values.
        /// </summary>
        /// <param name = "username">The stored username.</param>
        /// <param name = "statistics">The stored statistics snapshot.</param>
        /// <param name = "picture">The picture snapshot, which may contain absent content.</param>
        /// <returns>A profile without operation failure flags.</returns>
        public static PlayerProfile FromStoredProfile(
            string username,
            PlayerStatistics statistics,
            ProfilePicture picture)
        {
            return new PlayerProfile
            {
                Username = username,
                Statistics = statistics ?? throw new ArgumentNullException(nameof(statistics)),
                Picture = picture ?? throw new ArgumentNullException(nameof(picture))
            };
        }
    }
}
