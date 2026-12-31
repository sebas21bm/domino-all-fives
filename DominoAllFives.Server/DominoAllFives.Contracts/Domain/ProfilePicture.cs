using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents optional image content independently of its storage path.
    /// </summary>
    [DataContract]
    public sealed class ProfilePicture
    {
        /// <summary>
        /// Serialized image payload used to render the profile photograph.
        /// </summary>
        [DataMember(Name = "ImageData", Order = 2, IsRequired = true)]
        private readonly byte[] _imageData;

        /// <summary>
        /// Name supplied with the upload for file format validation.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public string OriginalFileName { get; private set; }

        /// <summary>Returns a defensive copy of the payload, or null for no picture.</summary>
        public byte[] ImageData
        {
            get
            {
                return _imageData == null ? null : (byte[])_imageData.Clone();
            }
        }

        private ProfilePicture(string originalFileName, byte[] imageData)
        {
            OriginalFileName = originalFileName;
            _imageData = imageData == null ? null : (byte[])imageData.Clone();
        }

        /// <summary>
        /// Captures stored content, including an absent picture, without upload validation.
        /// </summary>
        /// <param name = "imageData">Stored content or null for an absent picture.</param>
        /// <returns>An independent picture snapshot.</returns>
        public static ProfilePicture FromStoredContent(byte[] imageData)
        {
            return new ProfilePicture(null, imageData);
        }

        /// <summary>
        /// Captures selection metadata while leaving ordered upload validation to the operation.
        /// </summary>
        /// <param name = "originalFileName">
        /// The selected name, never a trusted storage path.
        /// </param>
        /// <param name = "imageData">The selected content to copy.</param>
        /// <returns>An independent selection snapshot.</returns>
        public static ProfilePicture FromSelectedContent(string originalFileName, byte[] imageData)
        {
            return new ProfilePicture(originalFileName, imageData);
        }
    }
}
