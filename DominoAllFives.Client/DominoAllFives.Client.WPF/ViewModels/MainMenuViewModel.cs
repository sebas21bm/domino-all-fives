using System.Windows;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.ViewModels.Base;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public class MainMenuViewModel : ViewModelBase
    {
        private IFrameNavigationService _navigationService;
        private SessionLifecycle _sessionLifecycle;
        private readonly PlayerSession _playerSession;
        public string Username
        {
            get
            {
                return _playerSession.Username;
            }
        }
        public bool IsGuest
        {
            get
            {
                return _playerSession.IsGuest;
            }
        }
        public Visibility AccountFeaturesVisibility
        {
            get
            {
                return _playerSession.IsAuthenticated ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        public RelayCommand GoToProfileCommand { get; }
        public RelayCommand GoToFriendsCommand { get; }
        public RelayCommand GoToSettingsCommand { get; }
        public RelayCommand LogoutCommand { get; }
        public RelayCommand ExitGameCommand { get; }
        public RelayCommand ShowHowToPlayCommand { get; }
        public RelayCommand ShowLeaderboardCommand { get; }
        public RelayCommand GoToCreateGameCommand { get; }
        public RelayCommand GoToJoinRoomCommand { get; }

        public MainMenuViewModel(PlayerSession playerSession)
        {
            _playerSession = playerSession;
            GoToProfileCommand = new RelayCommand(
                () => _navigationService.NavigateTo<ProfileViewModel>(), CanUseAccountFeatures);
            GoToFriendsCommand = new RelayCommand(
                () => _navigationService.NavigateTo<FriendsViewModel>(), CanUseAccountFeatures);
            GoToSettingsCommand = new RelayCommand(
                () => _navigationService.NavigateTo<GameSettingsViewModel>(), CanUseMenu);
            ShowHowToPlayCommand = new RelayCommand(
                () => _navigationService.NavigateTo<HowToPlayViewModel>(), CanUseMenu);
            ShowLeaderboardCommand = new RelayCommand(
                () => _navigationService.NavigateTo<RankingsViewModel>(), CanUseMenu);
            GoToCreateGameCommand = new RelayCommand(
                () => _navigationService.NavigateTo<CreateGameViewModel>(), CanUseAccountFeatures);
            GoToJoinRoomCommand = new RelayCommand(
                () => _navigationService.NavigateTo<JoinGameViewModel>(), CanUseMenu);
            LogoutCommand = new RelayCommand(Logout, CanLogout);
            ExitGameCommand = new RelayCommand(ExitGame, CanExitGame);
        }

        internal void Initialize(IFrameNavigationService navigationService, SessionLifecycle sessionLifecycle)
        {
            _navigationService = navigationService;
            _sessionLifecycle = sessionLifecycle;
        }

        private bool CanUseMenu()
        {
            return _sessionLifecycle != null && _playerSession.HasServerSession
                && !_sessionLifecycle.IsLoggingOut;
        }

        private bool CanUseAccountFeatures()
        {
            return CanUseMenu() && _playerSession.IsAuthenticated;
        }

        private bool CanLogout()
        {
            return _playerSession.HasAccountSession && _sessionLifecycle?.CanLogout() == true;
        }

        private void Logout()
        {
            if (CanLogout())
            {
                _sessionLifecycle.Logout();
            }
        }

        private bool CanExitGame()
        {
            return IsGuest && CanUseMenu();
        }

        private void ExitGame()
        {
            if (CanExitGame())
            {
                Application.Current.MainWindow.Close();
            }
        }
    }
}
