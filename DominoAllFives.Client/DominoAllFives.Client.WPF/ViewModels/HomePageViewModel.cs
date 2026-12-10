using System.Collections.Generic;
using System.Windows;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.ViewModels
{
    public class HomePageViewModel : ViewModelBase
    {
        private IFrameNavigationService _navigationService;
        private ViewModelFactory _viewModelFactory;
        private IDialogService _dialogService;
        private ViewModelBase _currentModal;
        private bool _isModalVisible;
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
                SetProperty(ref _isModalVisible, value);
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
            AvailableLanguages = new List<LanguageOption>
            {
                new LanguageOption
                {
                    Code = "es-MX",
                    DisplayName = "Español (MX)"
                },
                new LanguageOption
                {
                    Code = "en-US",
                    DisplayName = "English (USA)"
                },
                new LanguageOption
                {
                    Code = "pt-BR",
                    DisplayName = "Português (BR)"
                }
            };
            _selectedLanguage = LanguageManager.Instance.CurrentLanguageCode;
            ShowLoginCommand = new RelayCommand(OpenLoginModal);
            PlayAsGuestCommand = new RelayCommand(IgnoreUnavailableCommand, () => false);
            ExitGameCommand = new RelayCommand(ExitGame);
        }

        public void Initialize(
            IFrameNavigationService navigationService,
            ViewModelFactory viewModelFactory,
            IDialogService dialogService)
        {
            _navigationService = navigationService;
            _viewModelFactory = viewModelFactory;
            _dialogService = dialogService;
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
            CloseModal();
            _navigationService.NavigateTo<MainMenuViewModel>();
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
            VerifyEmailViewModel verification = _viewModelFactory.CreateVerifyEmail(
                registration, OpenUploadProfilePictureModal,
                () => CurrentModal = registerModal, OpenLoginModal);
            CurrentModal = verification;
            verification.ResendCodeCommand.Execute(null);
        }

        private void OpenUploadProfilePictureModal()
        {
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
            CurrentModal = _viewModelFactory.CreateRecoverAccount(OpenRecoveryVerification, OpenLoginModal);
            IsModalVisible = true;
        }

        private void OpenRecoveryVerification(string email)
        {
            VerifyEmailViewModel verification = _viewModelFactory.CreateRecoveryVerification(email, OpenLoginModal);
            CurrentModal = verification;
            verification.ResendCodeCommand.Execute(null);
        }

        private void ExitGame()
        {
            Application.Current.Shutdown();
        }

        private static void IgnoreUnavailableCommand()
        {
        }
    }
}
