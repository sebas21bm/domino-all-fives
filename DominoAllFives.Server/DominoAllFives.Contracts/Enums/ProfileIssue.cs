using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Enums
{
    /// <summary>Identifies expected profile and profile picture rejections.</summary>
    [DataContract]
    public enum ProfileIssue
    {
        /// <summary>
        /// The requested account could not be located.
        /// </summary>
        [EnumMember]
        PlayerNotFound,
        /// <summary>
        /// The display name does not satisfy the naming rules.
        /// </summary>
        [EnumMember]
        InvalidUsername,
        /// <summary>
        /// The submitted name matches the current display name.
        /// </summary>
        [EnumMember]
        SameUsername,
        /// <summary>
        /// Another account has reserved the requested name.
        /// </summary>
        [EnumMember]
        UsernameAlreadyExists,
        /// <summary>
        /// The selected image format is unsupported.
        /// </summary>
        [EnumMember]
        InvalidProfilePictureFormat,
        /// <summary>
        /// The submitted image exceeds the upload limit.
        /// </summary>
        [EnumMember]
        ProfilePictureTooLarge,
        /// <summary>
        /// The supplied data cannot be accepted as a profile picture.
        /// </summary>
        [EnumMember]
        InvalidProfilePicture
    }
}
