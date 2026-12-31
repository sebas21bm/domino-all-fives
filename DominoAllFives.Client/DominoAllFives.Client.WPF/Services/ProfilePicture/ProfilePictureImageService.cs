using System;
using System.IO;
using System.Runtime.InteropServices;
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
            "pack://application:,,,/DominoAllFives.Client.WPF;component/Assets/Images/ProfilePictures/defaultProfilePic.png";

        private readonly ILogger<ProfilePictureImageService> _logger;

        /// <summary>
        /// Shared marker for participants whose stored picture could not be displayed.
        /// </summary>
        public static BitmapImage UnavailablePicture { get; } = CreateUnavailablePicture();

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
        /// The profile picture, the default avatar for an absent file,
        /// or the unavailable marker for a read failure.
        /// </returns>
        public BitmapImage GetProfilePicture(byte[] profilePictureData)
        {
            return GetParticipantPicture(profilePictureData);
        }

        /// <summary>Loads the avatar shared by the lobby and the match result.</summary>
        /// <param name="imageData">
        /// Null for no picture, empty for an unreadable stored file.
        /// </param>
        /// <returns>The avatar, default picture or unavailable marker.</returns>
        public BitmapImage GetParticipantPicture(byte[] imageData)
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
            catch (ArgumentException ex)
            {
                return ReportDecodeFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                return ReportDecodeFailure(ex);
            }
            catch (NotSupportedException ex)
            {
                return ReportDecodeFailure(ex);
            }
            catch (FormatException ex)
            {
                return ReportDecodeFailure(ex);
            }
            catch (IOException ex)
            {
                return ReportDecodeFailure(ex);
            }
            catch (COMException ex)
            {
                return ReportDecodeFailure(ex);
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

        private BitmapImage ReportDecodeFailure(Exception error)
        {
            _logger.LogWarning(error, "Unable to decode the participant's picture.");
            return UnavailablePicture;
        }

        private static BitmapImage CreateUnavailablePicture()
        {
            BitmapImage image = new BitmapImage(new Uri(
                "pack://application:,,,/DominoAllFives.Client.WPF;component/Assets/Images/ProfilePictures/unavailableProfilePic.png"));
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
