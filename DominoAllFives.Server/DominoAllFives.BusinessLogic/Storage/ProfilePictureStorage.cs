using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.BusinessLogic.Storage
{
    /// <summary>
    /// Manages the local storage of player profile pictures.
    /// </summary>
    public class ProfilePictureStorage
    {
        private const string ApplicationFolderName = "DominoAllFives";
        private const string ProfilePicturesFolderName = "ProfilePictures";
        private readonly ILogger<ProfilePictureStorage> _logger;
        public ProfilePictureStorage(ILogger<ProfilePictureStorage> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Generates a unique file name for a player's profile picture.
        /// </summary>
        /// <param name = "playerId">
        /// Identifier of the player who owns the profile picture.
        /// </param>
        /// <param name = "originalFileName">
        /// Original name of the selected image file.
        /// </param>
        /// <returns>
        /// A unique file name for storing the profile picture.
        /// </returns>
        public string GenerateFileName(int playerId, string originalFileName)
        {
            string extension = Path.GetExtension(originalFileName).ToLowerInvariant();
            return string.Format(
                "player_{0}_{1}{2}",
                playerId,
                Guid.NewGuid().ToString("N"),
                extension);
        }

        /// <summary>
        /// Gets the data of a stored profile picture.
        /// </summary>
        /// <param name = "profilePictureFileName">
        /// The name of the stored profile picture file.
        /// </param>
        /// <returns>
        /// The profile picture data, or an empty array when the picture
        /// is not available.
        /// </returns>
        public byte[] GetProfilePictureData(string profilePictureFileName)
        {
            if (string.IsNullOrWhiteSpace(profilePictureFileName))
            {
                return Array.Empty<byte>();
            }

            string profilePicturePath = GetProfilePicturePath(profilePictureFileName);
            if (!File.Exists(profilePicturePath))
            {
                return Array.Empty<byte>();
            }

            try
            {
                return File.ReadAllBytes(profilePicturePath);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to read profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return Array.Empty<byte>();
            }
            catch (PathTooLongException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to read profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return Array.Empty<byte>();
            }
            catch (DirectoryNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to read profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return Array.Empty<byte>();
            }
            catch (IOException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to read profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return Array.Empty<byte>();
            }
        }

        /// <summary>Creates a bounded preview from the existing stored picture.</summary>
        public byte[] GetProfileThumbnail(string profilePictureFileName)
        {
            const int MaximumThumbnailDimension = 48;
            const int MaximumSourceDimension = 4096;
            byte[] imageData = GetProfilePictureData(profilePictureFileName);
            if (imageData.Length == 0)
            {
                return Array.Empty<byte>();
            }

            try
            {
                using (var source = new MemoryStream(imageData, writable: false))
                using (Image image = DecodeThumbnailSource(source))
                {
                    if (image == null || image.Width > MaximumSourceDimension
                        || image.Height > MaximumSourceDimension)
                    {
                        return Array.Empty<byte>();
                    }

                    int longestSide = Math.Max(image.Width, image.Height);
                    double scale = Math.Min(1, (double)MaximumThumbnailDimension / longestSide);
                    int width = Math.Max(1, (int)(image.Width * scale));
                    int height = Math.Max(1, (int)(image.Height * scale));
                    using (var thumbnail = new Bitmap(width, height))
                    using (var target = new MemoryStream())
                    {
                        using (Graphics graphics = Graphics.FromImage(thumbnail))
                        {
                            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            graphics.DrawImage(image, 0, 0, width, height);
                        }

                        thumbnail.Save(target, ImageFormat.Png);
                        return target.ToArray();
                    }
                }
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Unable to decode a stored profile picture for its thumbnail.");
                return Array.Empty<byte>();
            }
            catch (ExternalException ex)
            {
                _logger.LogWarning(ex, "Unable to render a profile thumbnail.");
                return Array.Empty<byte>();
            }
        }

        private Image DecodeThumbnailSource(Stream source)
        {
            try
            {
                return Image.FromStream(source);
            }
            catch (OutOfMemoryException ex)
            {
                // GDI+ can report an invalid image stream as an out-of-memory error.
                _logger.LogWarning(ex, "Unable to decode a stored profile picture for its thumbnail.");
                return null;
            }
        }

        /// <summary>
        /// Saves profile picture data using the specified file name.
        /// </summary>
        /// <param name = "profilePictureFileName">
        /// The name used to store the profile picture.
        /// </param>
        /// <param name = "imageData">
        /// The profile picture data.
        /// </param>
        public void SaveProfilePicture(string profilePictureFileName, byte[] imageData)
        {
            string profilePicturesDirectory = GetProfilePicturesDirectory();
            if (!Directory.Exists(profilePicturesDirectory))
            {
                Directory.CreateDirectory(profilePicturesDirectory);
            }

            string profilePicturePath = GetProfilePicturePath(profilePictureFileName);
            File.WriteAllBytes(profilePicturePath, imageData);
        }

        /// <summary>
        /// Deletes a stored profile picture when it exists.
        /// </summary>
        /// <param name = "profilePictureFileName">
        /// The name of the stored profile picture file.
        /// </param>
        public void DeleteProfilePicture(string profilePictureFileName)
        {
            if (string.IsNullOrWhiteSpace(profilePictureFileName))
            {
                return;
            }

            string profilePicturePath = GetProfilePicturePath(profilePictureFileName);
            if (!File.Exists(profilePicturePath))
            {
                return;
            }

            File.Delete(profilePicturePath);
        }

        /// <summary>
        /// Attempts to delete a stored profile picture during a cleanup operation.
        /// </summary>
        /// <param name = "profilePictureFileName">
        /// The name of the stored profile picture file.
        /// </param>
        /// <returns>
        /// True when the file does not exist or was successfully deleted;
        /// otherwise, false.
        /// </returns>
        public bool TryDeleteProfilePicture(string profilePictureFileName)
        {
            if (string.IsNullOrWhiteSpace(profilePictureFileName))
            {
                return true;
            }

            try
            {
                DeleteProfilePicture(profilePictureFileName);
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to delete profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return false;
            }
            catch (PathTooLongException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to delete profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return false;
            }
            catch (DirectoryNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to delete profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return false;
            }
            catch (IOException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to delete profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return false;
            }
        }

        private string GetProfilePicturesDirectory()
        {
            string localApplicationData =
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(
                localApplicationData,
                ApplicationFolderName,
                ProfilePicturesFolderName);
        }

        private string GetProfilePicturePath(string profilePictureFileName)
        {
            return Path.Combine(GetProfilePicturesDirectory(), profilePictureFileName);
        }
    }
}
