using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.Services.ProfilePicture
{
    /// <summary>
    /// Converts profile picture data into images that can be displayed
    /// by the WPF client.
    /// </summary>
    public class ProfilePictureImageService
    {
        private const string DefaultProfilePictureUri =
            "pack://application:,,,/Assets/Images/ProfilePictures/defaultProfilePic.png";
        private readonly ILogger<ProfilePictureImageService> _logger;

        /// <summary>Shared marker for participants whose stored picture could not be displayed.</summary>
        public static ImageSource UnavailablePicture { get; } = CreateUnavailablePicture();

        public ProfilePictureImageService(ILogger<ProfilePictureImageService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Creates a profile picture from the specified image data.
        /// </summary>
        /// <param name = "profilePictureData">
        /// The profile picture data.
        /// </param>
        /// <returns>
        /// The profile picture, or the default profile picture when
        /// the provided data is not available or cannot be loaded.
        /// </returns>
        public BitmapImage GetProfilePicture(byte[] profilePictureData)
        {
            if (profilePictureData == null || profilePictureData.Length == 0)
            {
                return GetDefaultProfilePicture();
            }

            try
            {
                return DecodePicture(profilePictureData);
            }
            catch (Exception ex) when (IsPictureError(ex))
            {
                _logger.LogWarning(ex, "Unable to decode the profile picture.");
                return GetDefaultProfilePicture();
            }
        }

        /// <summary>Loads the avatar shared by the lobby and the match result.</summary>
        /// <param name="imageData">Null for no picture, empty for an unreadable stored file.</param>
        /// <returns>The avatar, default picture or unavailable marker.</returns>
        public ImageSource GetParticipantPicture(byte[] imageData)
        {
            if (imageData == null)
            {
                return GetDefaultProfilePicture();
            }

            if (imageData.Length == 0)
            {
                _logger.LogWarning("The participant's stored picture was unavailable.");
                return UnavailablePicture;
            }

            try
            {
                return DecodePicture(imageData);
            }
            catch (Exception ex) when (IsPictureError(ex))
            {
                _logger.LogWarning(ex, "Unable to decode the participant's picture.");
                return UnavailablePicture;
            }
        }

        private static BitmapImage DecodePicture(byte[] imageData)
        {
            using (MemoryStream stream = new MemoryStream(imageData))
            {
                BitmapImage picture = new BitmapImage();
                picture.BeginInit();
                picture.CacheOption = BitmapCacheOption.OnLoad;
                picture.StreamSource = stream;
                picture.EndInit();
                picture.Freeze();
                return picture;
            }
        }

        private static bool IsPictureError(Exception error)
        {
            return error is ArgumentException
                || error is InvalidOperationException
                || error is NotSupportedException
                || error is FormatException
                || error is IOException
                || error is COMException;
        }

        private static DrawingImage CreateUnavailablePicture()
        {
            DrawingGroup icon = new DrawingGroup();
            using (DrawingContext drawing = icon.Open())
            {
                drawing.DrawRectangle(Brushes.Transparent, null, new System.Windows.Rect(0, 0, 32, 32));
                drawing.DrawGeometry(null, new Pen(Brushes.Ivory, 1.5),
                    Geometry.Parse("M7,10 H25 V22 H7 Z M7,20 L12,15 16,19 20,15 25,20"));
                drawing.DrawGeometry(null, new Pen(Brushes.Firebrick, 2.5), Geometry.Parse("M6,6 L26,26"));
            }
            DrawingImage image = new DrawingImage(icon);
            image.Freeze();
            return image;
        }

        private BitmapImage GetDefaultProfilePicture()
        {
            try
            {
                BitmapImage defaultProfilePicture =
                    new BitmapImage(
                    new Uri(
                    DefaultProfilePictureUri,
                    UriKind.Absolute));
                defaultProfilePicture.Freeze();
                return defaultProfilePicture;
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Unable to load the default profile picture.");
                return new BitmapImage();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Unable to load the default profile picture.");
                return new BitmapImage();
            }
            catch (NotSupportedException ex)
            {
                _logger.LogError(ex, "Unable to load the default profile picture.");
                return new BitmapImage();
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Unable to load the default profile picture.");
                return new BitmapImage();
            }
        }
    }
}
