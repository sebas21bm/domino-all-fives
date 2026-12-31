using System;
using System.Windows.Media.Imaging;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Models
{
    /// <summary>A player or pending request displayed in Friends.</summary>
    public sealed class SocialPlayerRow
    {
        public int PlayerId { get; }
        public string Username { get; }
        public BitmapImage Avatar { get; }
        public bool IsOnline { get; }
        private DateTime? RequestDate { get; }

        public string RequestDateText
        {
            get
            {
                return RequestDate?.ToString("g", LanguageManager.Instance.CurrentCulture);
            }
        }

        internal int? RequestId { get; }
        internal SocialRelationship Relationship { get; }

        public string PresenceText
        {
            get
            {
                string key = IsOnline ? "Global_lblOnline" : "Global_lblOffline";
                return LanguageManager.Instance[key];
            }
        }

        public string RelationshipText
        {
            get
            {
                return LanguageManager.Instance[SocialRelationshipLabels.Status(Relationship)];
            }
        }

        internal SocialPlayerRow(
            SocialPlayer player,
            BitmapImage avatar,
            int? requestId = null,
            DateTime? timestamp = null)
        {
            PlayerId = player.IdPlayer;
            Username = player.Username;
            Avatar = avatar;
            RequestId = requestId ?? player.RequestId;
            IsOnline = player.IsOnline;
            Relationship = player.Relationship;
            if (timestamp.HasValue)
            {
                RequestDate = DateTime.SpecifyKind(timestamp.Value, DateTimeKind.Utc).ToLocalTime();
            }
        }
    }
}
