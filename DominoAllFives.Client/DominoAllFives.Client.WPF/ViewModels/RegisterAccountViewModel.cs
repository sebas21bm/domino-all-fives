using System;
using System.Windows.Controls;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Captures and confirms account details before email verification.</summary>
    public class RegisterAccountViewModel : ViewModelBase
    {
        private const int RequiredPasswordBoxes = 2;
        private IDialogService _dialogService;
        private readonly Action<AccountRegistration> _onVerify;

        private string _username;
        private string _email;

        private bool _isUsernameRequiredVisible;
        private bool _isEmailRequiredVisible;
        private bool _isPasswordRequiredVisible;
        private bool _isConfirmPasswordRequiredVisible;

        public string Username
        {
            get
            {
                return _username;
            }
            set
            {
                SetProperty(ref _username, value);
            }
        }

        public string Email
        {
            get
            {
                return _email;
            }
            set
            {
                SetProperty(ref _email, value);
            }
        }

        public bool IsUsernameRequiredVisible
        {
            get
            {
                return _isUsernameRequiredVisible;
            }
            set
            {
                SetProperty(ref _isUsernameRequiredVisible, value);
            }
        }

        public bool IsEmailRequiredVisible
        {
            get
            {
                return _isEmailRequiredVisible;
            }
            set
            {
                SetProperty(ref _isEmailRequiredVisible, value);
            }
        }

        public bool IsPasswordRequiredVisible
        {
            get
            {
                return _isPasswordRequiredVisible;
            }
            set
            {
                SetProperty(ref _isPasswordRequiredVisible, value);
            }
        }

        public bool IsConfirmPasswordRequiredVisible
        {
            get
            {
                return _isConfirmPasswordRequiredVisible;
            }
            set
            {
                SetProperty(ref _isConfirmPasswordRequiredVisible, value);
            }
        }

        public RelayCommand RegisterCommand { get; }
        public RelayCommand CancelCommand { get; }

        public RegisterAccountViewModel(Action<AccountRegistration> onVerify, Action onCancel)
        {
            _onVerify = onVerify;
            _username = string.Empty;
            _email = string.Empty;
            RegisterCommand = new RelayCommand(ExecuteRegister);
            CancelCommand = new RelayCommand(onCancel);
        }

        public void Initialize(IDialogService dialogService)
        {
            _dialogService = dialogService;
        }

        private void ExecuteRegister(object parameter)
        {
            PasswordBox[] passwordBoxes = parameter as PasswordBox[];

            if (passwordBoxes == null ||
                passwordBoxes.Length < RequiredPasswordBoxes)
            {
                return;
            }

            string password = passwordBoxes[0]?.Password;
            string confirmPassword = passwordBoxes[1]?.Password;

            if (!ValidateRequiredFields(
                password,
                confirmPassword))
            {
                return;
            }

            if (password != confirmPassword)
            {
                _dialogService.ShowDialog(FailureDialogs.Create(DialogType.Warning,
                    "MessageAccount_msgIncorrectPasswordTitle",
                        "MessageAccount_msgIncorrectPassword"));
                return;
            }

            AccountRegistration registrationData = new AccountRegistration
            {
                Username = Username.Trim(),
                Email = Email.Trim(),
                Password = password,
                PreferredLanguageId = LanguageManager.Instance.CurrentLanguageCode
            };
            _onVerify(registrationData);
        }

        private bool ValidateRequiredFields(
            string password,
            string confirmPassword)
        {
            IsUsernameRequiredVisible =
                string.IsNullOrWhiteSpace(Username);

            IsEmailRequiredVisible =
                string.IsNullOrWhiteSpace(Email);

            IsPasswordRequiredVisible =
                string.IsNullOrWhiteSpace(password);

            IsConfirmPasswordRequiredVisible =
                string.IsNullOrWhiteSpace(confirmPassword);

            return !IsUsernameRequiredVisible &&
                   !IsEmailRequiredVisible &&
                   !IsPasswordRequiredVisible &&
                   !IsConfirmPasswordRequiredVisible;
        }
    }
}
