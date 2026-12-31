using System;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Rules;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace DominoAllFives.Client.WPF.Services
{
    /// <summary>
    /// Provides operations for selecting and reading
    /// profile picture files.
    /// </summary>
    public class ProfilePictureFileService
    {
        private readonly ILogger<ProfilePictureFileService> _logger;

        public ProfilePictureFileService(ILogger<ProfilePictureFileService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Allows the user to select a profile picture
        /// and reads its contents.
        /// </summary>
        public ProfilePictureFileResult SelectProfilePicture()
        {
            OpenFileDialog fileDialog = new OpenFileDialog
            {
                Filter = LanguageManager.Instance["Profile_lblImageFiles"]
                    + " (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                Multiselect = false
            };
            bool? result = fileDialog.ShowDialog();
            if (result != true)
            {
                return new ProfilePictureFileResult
                {
                    IsSuccessful = false,
                    WasCancelled = true
                };
            }

            try
            {
                using (FileStream stream = File.OpenRead(fileDialog.FileName))
                {
                    return ReadSelection(stream, Path.GetFileName(fileDialog.FileName));
                }
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Unable to read the selected profile picture file.");
                return CreateFailureResult();
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "Access to the selected profile picture file was denied.");
                return CreateFailureResult();
            }
        }

        internal static ProfilePictureFileResult ReadSelection(Stream stream, string fileName)
        {
            long length = stream.Length;
            if (length == 0 || length > ServiceLimits.ProfilePictureBytes)
            {
                return new ProfilePictureFileResult
                {
                    TooLarge = length > ServiceLimits.ProfilePictureBytes
                };
            }

            using (BinaryReader reader = new BinaryReader(
                stream, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                byte[] data = reader.ReadBytes((int)length);
                return new ProfilePictureFileResult
                {
                    IsSuccessful = data.Length == length,
                    ImageData = data,
                    FileName = fileName
                };
            }
        }

        private ProfilePictureFileResult CreateFailureResult()
        {
            return new ProfilePictureFileResult
            {
                IsSuccessful = false,
                WasCancelled = false
            };
        }
    }
}
