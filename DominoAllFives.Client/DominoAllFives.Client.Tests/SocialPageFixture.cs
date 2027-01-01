using System;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels;

namespace DominoAllFives.Client.Tests
{
    internal sealed class SocialPageFixture : IDisposable
    {
        private readonly SessionLifecycle _lifecycle;

        internal FriendsViewModel Friends { get; }
        internal PlayerProfileViewModel Profile { get; }

        internal SocialPageFixture()
        {
            PlayerSession session = new PlayerSession();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            IDialogService dialogs = new MainWindowViewModel().DialogService;
            _lifecycle = new SessionLifecycle(session, new SessionClient(), navigation, dialogs);
            SocialClient service = new SocialClient();
            ProfilePictureImageService pictures = new ProfilePictureImageService(
                new TestLogger<ProfilePictureImageService>());
            Friends = new FriendsViewModel(session, navigation, _lifecycle, service, dialogs, pictures);
            Profile = new PlayerProfileViewModel(2, session, navigation, service, dialogs, pictures);
        }

        public void Dispose()
        {
            _lifecycle.StopMonitoring();
        }
    }
}
