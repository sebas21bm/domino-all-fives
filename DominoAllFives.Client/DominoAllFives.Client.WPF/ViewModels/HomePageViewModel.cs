using System;
using System.Collections.Generic;
using System.Windows;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public class HomePageViewModel : ViewModelBase
    {
        private readonly PlayerSession _playerSession;
        private readonly ILogger<HomePageViewModel> _logger =
            LoggerFactoryProvider.CreateLogger<HomePageViewModel>();
        private ISessionClient _sessionClient;
        private IFrameNavigationService _navigationService;
        private ViewModelFactory _viewModelFactory;
        private IDialogService _dialogService;
        private ViewModelBase _currentModal;
        private bool _isModalVisible;
        private bool _isSigningInAsGuest;
        private string _selectedLanguage;

        public ViewModelBase CurrentModal
        {
            get
            {
                return _currentModal;
            }
            private set
            {
                SetProperty(ref _currentModal, value);
            }
        }

        public bool IsModalVisible
        {
            get
            {
                return _isModalVisible;
            }
            private set
            {
                if (SetProperty(ref _isModalVisible, value))
                {
                    ShowLoginCommand.RaiseCanExecuteChanged();
                    PlayAsGuestCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public string SelectedLanguage
        {
            get
            {
                return _selectedLanguage;
            }
            set
            {
                if (SetProperty(ref _selectedLanguage, value) && !string.IsNullOrEmpty(value))
                {
                    OnLanguageChanged(value);
                }
            }
        }

        public List<LanguageOption> AvailableLanguages { get; }
        public RelayCommand ShowLoginCommand { get; }
        public RelayCommand PlayAsGuestCommand { get; }
        public RelayCommand ExitGameCommand { get; }

        public HomePageViewModel(PlayerSession playerSession)
        {
            _playerSession = playerSession;
            AvailableLanguages = new List<LanguageOption>
            {
                new LanguageOption
                {
                    Code = "es-MX",
                    DisplayName = LanguageManager.Instance["Language_lblSpanish"]
                },
                new LanguageOption
                {
                    Code = "en-US",
                    DisplayName = LanguageManager.Instance["Language_lblEnglish"]
                },
                new LanguageOption
                {
                    Code = "pt-BR",
                    DisplayName = LanguageManager.Instance["Language_lblPortuguese"]
                }
            };
            _selectedLanguage = LanguageManager.Instance.CurrentLanguageCode;
            ShowLoginCommand = new RelayCommand(OpenLoginModal, CanStartAuthentication);
            PlayAsGuestCommand = new RelayCommand(PlayAsGuest, CanStartAuthentication);
            ExitGameCommand = new RelayCommand(ExitGame);
        }

        public void Initialize(
            IFrameNavigationService navigationService,
            ViewModelFactory viewModelFactory,
            IDialogService dialogService,
            ISessionClient sessionClient)
        {
            _navigationService = navigationService;
            _viewModelFactory = viewModelFactory;
            _dialogService = dialogService;
            _sessionClient = sessionClient;
        }

        private static GuestSession LoginAsGuestOnWorker(ISessionClient client)
        {
            return client.LoginAsGuest();
        }

        private bool CanStartAuthentication()
        {
            return !_isSigningInAsGuest && !IsModalVisible && !_playerSession.HasServerSession;
        }

        private void PlayAsGuest()
        {
            if (!CanStartAuthentication())
            {
                return;
            }

            SetGuestSignInInProgress(true);
            BackgroundJob<ISessionClient, GuestSession> job =
                new BackgroundJob<ISessionClient, GuestSession>(
                    LoginAsGuestOnWorker,
                        _sessionClient, CompleteGuestSignIn, HandleGuestSignInFailure);
            BackgroundWork.Start(job);
        }

        private void CompleteGuestSignIn(GuestSession guest, ISessionClient client)
        {
            SetGuestSignInInProgress(false);
            if (guest == null || guest.GuestId == Guid.Empty || guest.ParticipationId >= 0
                || string.IsNullOrWhiteSpace(guest.Username)
                || string.IsNullOrWhiteSpace(guest.SessionKey))
            {
                _logger.LogError("Authentication service returned an invalid guest session.");
                _dialogService.ShowDialog(FailureDialogs.ForTechnicalFailure(false));
                return;
            }

            _playerSession.StartGuest(
                guest.GuestId, guest.Username, guest.SessionKey, guest.ParticipationId);
            OnLoginSuccess();
        }

        private void HandleGuestSignInFailure(Exception error, ISessionClient client)
        {
            SetGuestSignInInProgress(false);
            _logger.LogWarning(
                error, "The authentication service could not start a guest session.");
            _dialogService.ShowDialog(FailureDialogs.ForTechnicalFailure(
                FailureDialogs.IsConnectionFailure(error)));
        }

        private void SetGuestSignInInProgress(bool value)
        {
            _isSigningInAsGuest = value;
            ShowLoginCommand.RaiseCanExecuteChanged();
            PlayAsGuestCommand.RaiseCanExecuteChanged();
        }

        private void OnLanguageChanged(string cultureCode)
        {
            LanguageManager.Instance.ChangeLanguage(cultureCode);
        }

        private void OpenLoginModal()
        {
            CurrentModal = _viewModelFactory.CreateLogin(
                OnLoginSuccess,
                CloseModal,
                OpenRegisterModal,
                OpenRecoverModal);
            IsModalVisible = true;
        }

        private void CloseModal()
        {
            CurrentModal = null;
            IsModalVisible = false;
        }

        private void OnLoginSuccess()
        {
            if (!_playerSession.HasServerSession)
            {
                return;
            }

            CloseModal();
            _navigationService.NavigateAsRoot<MainMenuViewModel>();
        }

        private void OpenRegisterModal()
        {
            CurrentModal = _viewModelFactory.CreateRegisterAccount(
                OpenVerificationModal,
                OpenLoginModal);
            IsModalVisible = true;
        }

        private void OpenVerificationModal(AccountRegistration registration)
        {
            ViewModelBase registerModal = CurrentModal;

            void RestoreRegistration()
            {
                CurrentModal = registerModal;
            }

            VerifyEmailViewModel verification = _viewModelFactory.CreateVerifyEmail(
                registration, OpenUploadProfilePictureModal,
                RestoreRegistration, OpenLoginModal);
            CurrentModal = verification;
            verification.ResendCodeCommand.Execute(null);
        }

        private void OpenUploadProfilePictureModal()
        {
            if (!_playerSession.HasAccountSession)
            {
                return;
            }

            CurrentModal = _viewModelFactory.CreateUploadProfilePicture(
                FinishRegistration, FinishRegistration);
            IsModalVisible = true;
        }

        private void FinishRegistration()
        {
            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Success,
                TitleKey = "MessageAccount_msgAccountCreatedTitle",
                MessageKey = "MessageAccount_msgAccountCreated",
                OnAccept = OnLoginSuccess
            });
        }

        private void OpenRecoverModal()
        {
            CurrentModal = _viewModelFactory.CreateRecoverAccount(
                OpenRecoveryVerification, OpenLoginModal);
            IsModalVisible = true;
        }

        private void OpenRecoveryVerification(string email)
        {
            VerifyEmailViewModel verification = _viewModelFactory.CreateRecoveryVerification(
                email, OpenLoginModal, OpenRecoverModal);
            CurrentModal = verification;
            verification.ResendCodeCommand.Execute(null);
        }

        private void ExitGame()
        {
            Application.Current.Shutdown();
        }

    }
}
