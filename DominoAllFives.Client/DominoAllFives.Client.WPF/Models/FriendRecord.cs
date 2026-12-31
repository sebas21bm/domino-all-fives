using System.Windows.Media.Imaging;

namespace DominoAllFives.Client.WPF.Models
{
    /// <summary>
    /// Represents an eligible friend displayed in the lobby invitation modal.
    /// </summary>
    public sealed class FriendRecord
    {
        public int PlayerId { get; set; }

        public string Username { get; set; }

        public BitmapImage Avatar { get; set; }

        public bool IsInvited { get; set; }

        public bool CanInvite
        {
            get
            {
                return !IsInvited;
            }
        }
    }
}