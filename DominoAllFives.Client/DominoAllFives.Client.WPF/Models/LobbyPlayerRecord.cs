using System;
using System.Windows.Media;

namespace DominoAllFives.Client.WPF.Models
{
    public sealed class LobbyPlayerRecord
    {
        public int PlayerId { get; }
        public string Username { get; }
        public ImageSource AvatarImage { get; }
        public bool IsDisconnected { get; }
        public bool IsHost { get; }
        public bool IsCurrentPlayer { get; }
        public bool IsGuest { get; }

        public LobbyPlayerRecord(
            LobbyService.Player player,
            ImageSource avatarImage,
            int? hostPlayerId,
            int? currentPlayerId)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            int playerId = player.PlayerId;
            string username = player.Username;
            if (player.IsGuest ? playerId >= 0 : playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException(null, nameof(username));
            }

            PlayerId = playerId;
            Username = username;
            IsDisconnected = player.Presence == LobbyService.PlayerPresence.Offline;
            AvatarImage = avatarImage ?? throw new ArgumentNullException(nameof(avatarImage));
            IsHost = playerId == hostPlayerId;
            IsCurrentPlayer = playerId == currentPlayerId;
            IsGuest = player.IsGuest;
        }
    }
}