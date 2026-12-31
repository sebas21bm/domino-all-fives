using System;
using System.Runtime.Serialization;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Domain
{
    /// <summary>
    /// Represents account identity, preference and server-reconstructed access restrictions.
    /// </summary>
    [DataContract]
    public sealed class PlayerAccount
    {
        private const int MaximumLanguageIdLength = 10;

        /// <summary>
        /// Identifies the player associated with this record.
        /// </summary>
        [DataMember(Order = 1, IsRequired = true)]
        public int PlayerId { get; private set; }

        /// <summary>
        /// Display name used to identify this player to other users.
        /// </summary>
        [DataMember(Order = 2, IsRequired = true)]
        public string Username { get; private set; }

        /// <summary>
        /// Identifies the language to apply when the account signs in.
        /// </summary>
        [DataMember(Order = 3, IsRequired = true)]
        public string PreferredLanguageId { get; private set; }

        /// <summary>
        /// Access restrictions evaluated for this account.
        /// </summary>
        [DataMember(Order = 4, IsRequired = true)]
        public AccountAccessStatus AccessStatus { get; private set; }

        /// <summary>
        /// Private credential used to authorize requests during this session.
        /// </summary>
        [DataMember(Order = 5)]
        public string SessionKey { get; private set; }

        private PlayerAccount()
        {
        }

        /// <summary>
        /// Reconstructs an account without including credentials or persistence entities.
        /// </summary>
        /// <param name = "playerId">The account identifier.</param>
        /// <param name = "username">The stored or requested username.</param>
        /// <param name = "preferredLanguageId">
        /// The preferred language identifier associated with the account.
        /// </param>
        /// <param name = "accessStatus">The restrictions reconstructed by the server.</param>
        /// <returns>The domain value produced by the operation.</returns>
        public static PlayerAccount FromStoredAccount(
            int playerId,
            string username,
            string preferredLanguageId,
            AccountAccessStatus accessStatus)
        {
            PlayerAccount account = new PlayerAccount
            {
                PlayerId = playerId,
                Username = username,
                AccessStatus = accessStatus
                    ?? throw new ArgumentNullException(nameof(accessStatus))
            };
            account.SetPreferredLanguage(preferredLanguageId);
            return account;
        }

        /// <summary>
        /// Maps the preferred language stored with the account.
        /// </summary>
        /// <param name = "preferredLanguageId">
        /// The preferred language identifier associated with the account.
        /// </param>
        public void SetPreferredLanguage(string preferredLanguageId)
        {
            if (preferredLanguageId == null)
            {
                throw new ArgumentNullException(nameof(preferredLanguageId));
            }

            if (!IsPreferredLanguageValid(preferredLanguageId))
            {
                throw new ArgumentException(
                    "Invalid stored language identifier.",
                    nameof(preferredLanguageId));
            }

            PreferredLanguageId = preferredLanguageId;
        }

        /// <summary>
        /// Checks server-reconstructed restrictions without authenticating a client session.
        /// </summary>
        public LoginStatus EnsureCanLogin()
        {
            if (AccessStatus == null)
            {
                throw new InvalidOperationException(
                    "Account access restrictions are unavailable.");
            }

            return AccessStatus.EnsureCanLogin();
        }

        public void SetSessionKey(string sessionKey)
        {
            if (sessionKey == null)
            {
                throw new ArgumentNullException(nameof(sessionKey));
            }

            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new ArgumentException(null, nameof(sessionKey));
            }

            SessionKey = sessionKey;
        }

        private static bool IsPreferredLanguageValid(string preferredLanguageId)
        {
            return preferredLanguageId != null
                && preferredLanguageId.Length <= MaximumLanguageIdLength;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (AccessStatus == null || !IsPreferredLanguageValid(PreferredLanguageId))
            {
                throw new SerializationException("Invalid stored account state.");
            }
        }
    }
}
