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

            try
            {
                string profilePicturePath = GetProfilePicturePath(profilePictureFileName);
                byte[] content = File.ReadAllBytes(profilePicturePath);
                if (content.Length == 0)
                {
                    _logger.LogWarning("Stored profile picture {ProfilePictureFileName} is empty.",
                        profilePictureFileName);
                }
                return content;
            }
            catch (Exception ex) when (ex is IOException
                || ex is UnauthorizedAccessException
                || ex is NotSupportedException
                || ex is ArgumentException)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to read profile picture file {ProfilePictureFileName}.",
                    profilePictureFileName);
                return Array.Empty<byte>();
            }
        }

        /// <summary>Creates a thumbnail of a stored profile picture.</summary>
        /// <param name="profilePictureFileName">Stored file name, if present.</param>
        /// <param name="maximumDimension">Maximum thumbnail width or height in pixels.</param>
        /// <returns>
        /// PNG data, null if no picture was registered, or an empty array if the stored
        /// picture could not be read or rendered within the supported limits.
        /// </returns>
        public byte[] GetProfileThumbnail(string profilePictureFileName, int maximumDimension = 96)
        {
            const int MaximumSourceDimension = 4096;
            if (string.IsNullOrWhiteSpace(profilePictureFileName))
            {
                return null;
            }

            byte[] imageData = GetProfilePictureData(profilePictureFileName);
            if (imageData.Length == 0)
            {
                return Array.Empty<byte>();
            }

            try
            {
                using (MemoryStream source = new MemoryStream(imageData, writable: false))
                {
                    Image decoded;
                    try
                    {
                        decoded = Image.FromStream(source);
                    }
                    catch (OutOfMemoryException ex)
                    {
                        // GDI+ can report an invalid image stream as an out-of-memory error.
                        _logger.LogWarning(
                            ex, "Unable to decode a stored picture for its thumbnail.");
                        return Array.Empty<byte>();
                    }

                    using (Image image = decoded)
                    {
                        if (image.Width > MaximumSourceDimension
                            || image.Height > MaximumSourceDimension)
                        {
                            return Array.Empty<byte>();
                        }

                        int longestSide = Math.Max(image.Width, image.Height);
                        double scale = Math.Min(1, (double)maximumDimension / longestSide);
                        int width = Math.Max(1, (int)(image.Width * scale));
                        int height = Math.Max(1, (int)(image.Height * scale));
                        using (Bitmap thumbnail = new Bitmap(width, height))
                        using (MemoryStream target = new MemoryStream())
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
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex, "Unable to decode a stored profile picture for its thumbnail.");
                return Array.Empty<byte>();
            }
            catch (ExternalException ex)
            {
                _logger.LogWarning(ex, "Unable to render a profile thumbnail.");
                return Array.Empty<byte>();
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
