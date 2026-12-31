using System.Windows.Media.Imaging;

namespace DominoAllFives.Client.WPF.Models
{
    /// <summary>
    /// Represents a pending lobby invitation displayed in the JoinGame view.
    /// </summary>
    public sealed class GameInvitationRecord
    {
        public string Username { get; set; }

        public BitmapImage Avatar { get; set; }

        public string RoomCode { get; set; }
    }
}