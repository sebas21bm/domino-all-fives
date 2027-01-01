using System;

using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.Services
{
    /// <summary>
    /// Creates presentation models and injects implemented remote clients.
    /// </summary>
    public class ViewModelFactory : IDisposable
    {
        private readonly IFrameNavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ISessionClient _loginClient;
        private readonly IRegistrationClient _registrationClient;
        private readonly IRankingClient _rankingClient;
        private readonly IProfileClient _profileClient;
        private readonly IAccountClient _accountClient;
        private readonly ProfilePictureFileService _profilePictureFileService;
        private readonly PlayerSession _playerSession;
        private readonly ProfilePictureImageService _profilePictureImageService;
        private readonly SessionLifecycle _sessionLifecycle;
        private readonly SocialClient _socialClient = new SocialClient();
        private readonly IInvitationClient _invitationClient = new InvitationClient();
        private LobbyClient _lobbyService;

        public ViewModelFactory(
            IFrameNavigationService navigationService,
            IDialogService dialogService,
            ISessionClient loginClient,
            IRegistrationClient registrationClient,
            IRankingClient rankingClient,
            IProfileClient profileClient,
            IAccountClient accountClient,
            PlayerSession playerSession,
            ProfilePictureImageService profilePictureImageService)
        {
            _navigationService = navigationService ?? throw new ArgumentNullException(
                nameof(navigationService));
            _dialogService = dialogService ?? throw new ArgumentNullException(
                nameof(dialogService));
            _loginClient = loginClient ?? throw new ArgumentNullException(nameof(loginClient));
            _registrationClient = registrationClient ?? throw new ArgumentNullException(
                nameof(registrationClient));
            _rankingClient = rankingClient ?? throw new ArgumentNullException(
                nameof(rankingClient));
            _profileClient = profileClient ?? throw new ArgumentNullException(
                nameof(profileClient));
            _accountClient = accountClient ?? throw new ArgumentNullException(
                nameof(accountClient));
            _playerSession = playerSession ?? throw new ArgumentNullException(
                nameof(playerSession));
            _profilePictureImageService = profilePictureImageService
                ?? throw new ArgumentNullException(nameof(profilePictureImageService));
            _profilePictureFileService = new ProfilePictureFileService(
                LoggerFactoryProvider.CreateLogger<ProfilePictureFileService>());
            _lobbyService = new LobbyClient(_playerSession);
            _sessionLifecycle = new SessionLifecycle(
                _playerSession, _loginClient, _navigationService, _dialogService);
            _playerSession.SessionChanged += ReplaceLobbyClient;
        }

        public void Dispose()
        {
            StopSessionMonitoring();
            _lobbyService.Dispose();
        }

        public LoginViewModel CreateLogin(
            Action onLoginSuccess,
            Action onCancel,
            Action onGoToRegister,
            Action onGoToRecover)
        {
            LoginViewModel viewModel = new LoginViewModel(
                _playerSession,
                (onLoginSuccess, onCancel, onGoToRegister, onGoToRecover));
            viewModel.Initialize(
                _dialogService,
                _loginClient,
                LoggerFactoryProvider.CreateLogger<LoginViewModel>());
            return viewModel;
        }

        public RegisterAccountViewModel CreateRegisterAccount(
            Action<AccountRegistration> onVerify,
            Action onCancel)
        {
            RegisterAccountViewModel viewModel = new RegisterAccountViewModel(onVerify, onCancel);
            viewModel.Initialize(_dialogService);
            return viewModel;
        }

        public VerifyEmailViewModel CreateVerifyEmail(
            AccountRegistration registration, Action onRegistered, Action onBack, Action onLogin)
        {
            VerifyEmailViewModel viewModel = new VerifyEmailViewModel(
                registration, _playerSession, (onRegistered, onBack, onLogin));
            viewModel.Initialize(_registrationClient, _dialogService,
                LoggerFactoryProvider.CreateLogger<VerifyEmailViewModel>());
            return viewModel;
        }

        public UploadProfilePictureViewModel CreateUploadProfilePicture(
            Action onFinishRegistration,
            Action onCancel)
        {
            UploadProfilePictureViewModel viewModel = new UploadProfilePictureViewModel(
                _playerSession,
                onFinishRegistration,
                onCancel);
            viewModel.Initialize(
                _dialogService,
                _profileClient,
                _profilePictureFileService,
                LoggerFactoryProvider.CreateLogger<UploadProfilePictureViewModel>());
            return viewModel;
        }

        public ChangePasswordViewModel CreateChangePassword(Action onSuccess, Action onCancel)
        {
            ChangePasswordViewModel viewModel = new ChangePasswordViewModel(
                _playerSession, onSuccess, onCancel);
            viewModel.Initialize(_dialogService, _accountClient,
                LoggerFactoryProvider.CreateLogger<ChangePasswordViewModel>());
            return viewModel;
        }

        public DeleteAccountViewModel CreateDeleteAccount(Action onSuccess, Action onCancel)
        {
            DeleteAccountViewModel viewModel = new DeleteAccountViewModel(
                _playerSession, onSuccess, onCancel);
            viewModel.Initialize(_dialogService, _accountClient,
                LoggerFactoryProvider.CreateLogger<DeleteAccountViewModel>());
            return viewModel;
        }

        public RecoverAccountViewModel CreateRecoverAccount(Action<string> onSend, Action onCancel)
        {
            return new RecoverAccountViewModel(onSend, onCancel);
        }

        public VerifyEmailViewModel CreateRecoveryVerification(
            string email, Action onLogin, Action onBack)
        {
            int SendRecoveryCode(Guid context, string password)
            {
                return _accountClient.RequestPasswordRecovery(email, context);
            }

            void RecoverPassword(Guid context, string code, string password)
            {
                _accountClient.RecoverPassword(email, context, code, password);
            }

            void VerifyRecoveryCode(Guid context, string code)
            {
                _accountClient.VerifyRecoveryCode(email, context, code);
            }

            VerifyEmailViewModel viewModel = new VerifyEmailViewModel(
                email,
                (SendRecoveryCode, RecoverPassword),
                (onLogin, onBack),
                VerifyRecoveryCode);
            viewModel.Initialize(_registrationClient, _dialogService,
                LoggerFactoryProvider.CreateLogger<VerifyEmailViewModel>());
            return viewModel;
        }

        public VerifyEmailViewModel CreateEmailChangeVerification(
            string email, Action onComplete, Action onBack)
        {
            string sessionKey = _playerSession.SessionKey;

            int SendEmailChangeCode(Guid context, string password)
            {
                return _accountClient.SendEmailChangeCode(sessionKey, email, password, context);
            }

            void ChangeEmail(Guid context, string code, string password)
            {
                _accountClient.ChangeEmail(sessionKey, email, password, context, code);
            }

            VerifyEmailViewModel viewModel = new VerifyEmailViewModel(
                email,
                (SendEmailChangeCode, ChangeEmail),
                (onComplete, onBack));
            viewModel.Initialize(_registrationClient, _dialogService,
                LoggerFactoryProvider.CreateLogger<VerifyEmailViewModel>());
            return viewModel;
        }

        public TViewModel Create<TViewModel>()
            where TViewModel : ViewModelBase
        {
            ViewModelBase viewModel;
            switch (typeof(TViewModel).Name)
            {
                case nameof(HomePageViewModel):
                    HomePageViewModel homePage = new HomePageViewModel(_playerSession);
                    homePage.Initialize(_navigationService, this, _dialogService, _loginClient);
                    viewModel = homePage;
                    break;
                case nameof(MainMenuViewModel):
                    MainMenuViewModel mainMenu = new MainMenuViewModel(_playerSession);
                    mainMenu.Initialize(_navigationService, _sessionLifecycle);
                    viewModel = mainMenu;
                    break;
                case nameof(RankingsViewModel):
                    viewModel = CreateRankings();
                    break;
                case nameof(CreateGameViewModel):
                    CreateGameViewModel createGame = new CreateGameViewModel(_playerSession);
                    createGame.Initialize(
                        _navigationService,
                        _lobbyService,
                        _dialogService,
                        LoggerFactoryProvider.CreateLogger<CreateGameViewModel>());
                    viewModel = createGame;
                    break;
                case nameof(JoinGameViewModel):
                    JoinGameViewModel joinGame = new JoinGameViewModel(_playerSession);
                    joinGame.ConfigureSessionLifecycle(_sessionLifecycle);
                    joinGame.ConfigureInvitations(_invitationClient, _profilePictureImageService);
                    joinGame.Initialize(
                        _navigationService,
                        _lobbyService,
                        _dialogService,
                        LoggerFactoryProvider.CreateLogger<JoinGameViewModel>());
                    viewModel = joinGame;
                    break;
                case nameof(LobbyViewModel):
                    LobbyViewModel lobby = new LobbyViewModel(_playerSession);
                    lobby.ConfigureLogger(LoggerFactoryProvider.CreateLogger<LobbyViewModel>());
                    lobby.ConfigureSessionLifecycle(_sessionLifecycle);
                    lobby.ConfigureInvitationClient(_invitationClient);
                    lobby.Initialize(
                        _navigationService,
                        _lobbyService,
                        _profilePictureImageService,
                        _dialogService);
                    viewModel = lobby;
                    break;
                default:
                    viewModel = CreateSecondaryViewModel<TViewModel>();
                    break;
            }

            return (TViewModel)viewModel;
        }

        internal string StopSessionMonitoring()
        {
            _playerSession.SessionChanged -= ReplaceLobbyClient;
            return _sessionLifecycle.StopMonitoring();
        }

        internal void LogoutOnShutdown(string sessionKey)
        {
            _sessionLifecycle.LogoutOnShutdown(sessionKey);
        }

        internal MatchViewModel CreateMatch(MatchNavigation context)
        {
            ChatClient chat = context.PlayerSession.HasAccountSession ? new ChatClient() : null;
            MatchViewModel match = new MatchViewModel(
                _navigationService, context, new MatchClient(), _dialogService, chat);
            match.ConfigureSessionLifecycle(_sessionLifecycle);
            return match;
        }

        internal PlayerProfileViewModel CreatePlayerProfile(int playerId)
        {
            return new PlayerProfileViewModel(playerId, _playerSession, _navigationService,
                _socialClient, _dialogService, _profilePictureImageService);
        }

        private RankingsViewModel CreateRankings()
        {
            RankingsViewModel rankings = new RankingsViewModel(_playerSession);
            rankings.Initialize(
                _navigationService,
                _rankingClient,
                _profilePictureImageService,
                _dialogService);
            return rankings;
        }

        private static bool ClosePreviousLobbyClient(LobbyClient client)
        {
            client.DisposeAfterSessionEnd();
            return true;
        }

        private static void CompleteLobbyCleanup(bool completed, LobbyClient client)
        {
        }

        private static void HandleLobbyCleanupFailure(Exception error, LobbyClient client)
        {
            LoggerFactoryProvider.CreateLogger<ViewModelFactory>().LogWarning(
                error, "The previous session's lobby channel could not be closed cleanly.");
        }

        private void ReplaceLobbyClient()
        {
            LobbyClient previousClient = _lobbyService;
            _lobbyService = new LobbyClient(_playerSession);
            if (previousClient.HasSession)
            {
                BackgroundJob<LobbyClient, bool> cleanup = new BackgroundJob<LobbyClient, bool>(
                    ClosePreviousLobbyClient,
                        previousClient, CompleteLobbyCleanup, HandleLobbyCleanupFailure);
                BackgroundWork.Start(cleanup);
            }
            else
            {
                previousClient.Dispose();
            }
        }

        private TViewModel CreateSecondaryViewModel<TViewModel>()
            where TViewModel : ViewModelBase
        {
            ViewModelBase viewModel;
            switch (typeof(TViewModel).Name)
            {
                case nameof(EditProfileViewModel):
                    EditProfileViewModel editProfile = new EditProfileViewModel(_playerSession);
                    editProfile.ConfigurePictures(
                        _profilePictureImageService,
                        _profilePictureFileService);
                    editProfile.Initialize(
                        _navigationService,
                        _profileClient,
                        _dialogService,
                        LoggerFactoryProvider.CreateLogger<EditProfileViewModel>());
                    viewModel = editProfile;
                    break;
                case nameof(FriendsViewModel):
                    viewModel = new FriendsViewModel(_playerSession, _navigationService,
                        _sessionLifecycle,
                            _socialClient, _dialogService, _profilePictureImageService);
                    break;
                case nameof(GameSettingsViewModel):
                    GameSettingsViewModel gameSettings = new GameSettingsViewModel(_playerSession);
                    gameSettings.ConfigureLogger(
                        LoggerFactoryProvider.CreateLogger<GameSettingsViewModel>());
                    gameSettings.ConfigureSessionLifecycle(_sessionLifecycle);
                    gameSettings.Initialize(
                        _navigationService, this, _dialogService, _accountClient);
                    viewModel = gameSettings;
                    break;
                case nameof(HowToPlayViewModel):
                    HowToPlayViewModel howToPlay = new HowToPlayViewModel();
                    howToPlay.Initialize(_navigationService);
                    viewModel = howToPlay;
                    break;
                case nameof(MatchHistoryViewModel):
                    viewModel = new MatchHistoryViewModel(
                        _playerSession, new MatchHistoryClient(), _navigationService,
                        _sessionLifecycle.EndSession);
                    break;
                case nameof(ProfileViewModel):
                    ProfileViewModel profile = new ProfileViewModel(_playerSession);
                    profile.ConfigureLogger(LoggerFactoryProvider.CreateLogger<ProfileViewModel>());
                    profile.Initialize(
                        _navigationService,
                        _profileClient,
                        _profilePictureImageService,
                        _dialogService);
                    viewModel = profile;
                    break;
                default:
                    throw new NotSupportedException(
                        $"No creation method registered for {typeof(TViewModel).FullName}.");
            }

            return (TViewModel)viewModel;
        }
    }
}