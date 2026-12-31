using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;
using RemotePicture = DominoAllFivesService.ProfilePicture;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>Invokes profile operations through a generated proxy per request.</summary>
    public sealed class ProfileClient : IProfileClient
    {
        private const string EndpointName = "PlayerProfileEndpoint";

        /// <inheritdoc/>
        public PlayerProfile GetMyProfile(string sessionKey)
        {
            PlayerProfile InvokeGetMyProfile(ProfileServiceClient proxy)
            {
                return proxy.GetMyProfile(sessionKey);
            }

            return WcfInvoker.Invoke<ProfileServiceClient, PlayerProfile>(
                CreateProxy, InvokeGetMyProfile);
        }

        /// <inheritdoc/>
        public void UpdateProfileName(string sessionKey, string username)
        {
            void InvokeUpdateProfileName(ProfileServiceClient proxy)
            {
                proxy.UpdateProfileName(sessionKey, username);
            }

            WcfInvoker.Invoke<ProfileServiceClient>(
                CreateProxy, InvokeUpdateProfileName);
        }

        /// <inheritdoc/>
        public void UpdateProfileWithPicture(
            string sessionKey,
            string username,
            RemotePicture picture)
        {
            void InvokeUpdateProfileWithPicture(ProfileServiceClient proxy)
            {
                proxy.UpdateProfileWithPicture(sessionKey, username, picture);
            }

            WcfInvoker.Invoke<ProfileServiceClient>(
                CreateProxy, InvokeUpdateProfileWithPicture);
        }

        /// <inheritdoc/>
        public void SetProfilePicture(string sessionKey, RemotePicture picture)
        {
            void InvokeSetProfilePicture(ProfileServiceClient proxy)
            {
                proxy.SetProfilePicture(sessionKey, picture);
            }

            WcfInvoker.Invoke<ProfileServiceClient>(
                CreateProxy, InvokeSetProfilePicture);
        }

        /// <inheritdoc/>
        public void RemoveProfilePicture(string sessionKey)
        {
            void InvokeRemoveProfilePicture(ProfileServiceClient proxy)
            {
                proxy.RemoveProfilePicture(sessionKey);
            }

            WcfInvoker.Invoke<ProfileServiceClient>(
                CreateProxy, InvokeRemoveProfilePicture);
        }

        private static ProfileServiceClient CreateProxy()
        {
            return new ProfileServiceClient(EndpointName);
        }
    }
}
