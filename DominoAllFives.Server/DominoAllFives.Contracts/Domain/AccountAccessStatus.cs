using System.Runtime.Serialization;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Applies access restrictions reconstructed from server persistence.
    /// </summary>
    [DataContract]
    public sealed class AccountAccessStatus
    {
        /// <summary>
        /// Indicates that the account was removed and cannot sign in.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public bool IsDeleted { get; private set; }

        /// <summary>
        /// Indicates that account access is restricted by a ban.
        /// </summary>
        [DataMember(Order = 2, IsRequired = true)]
        public bool IsBanned { get; private set; }

        private AccountAccessStatus()
        {
        }

        /// <summary>
        /// Reconstructs the stored account access flags.
        /// </summary>
        /// <param name = "isDeleted">The persisted logical deletion flag.</param>
        /// <param name = "isBanned">The persisted ban flag.</param>
        /// <returns>The domain value produced by the operation.</returns>
        public static AccountAccessStatus FromStoredState(bool isDeleted, bool isBanned)
        {
            return new AccountAccessStatus
            {
                IsDeleted = isDeleted,
                IsBanned = isBanned
            };
        }

        /// <summary>
        /// Determines whether the stored access flags allow sign-in.
        /// </summary>
        public LoginStatus EnsureCanLogin()
        {
            if (IsDeleted)
            {
                return LoginStatus.InvalidCredentials;
            }

            if (IsBanned)
            {
                return LoginStatus.Banned;
            }

            return LoginStatus.None;
        }
    }
}
