using System;
using System.Windows;
using System.Windows.Controls;
using DominoAllFives.Client.WPF.Commands;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels.Base;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF.ViewModels
{
    /// <summary>Handles the password change dialog for an authenticated account.</summary>
    public class ChangePasswordViewModel : ViewModelBase
    {
        private const int RequiredPasswordBoxes = 3;
        private readonly PlayerSession _playerSession;
        private readonly Action _onSuccess;
        private readonly Action _onCancel;
        private IDialogService _dialogService;
        private IAccountClient _accountClient;
        private ILogger<ChangePasswordViewModel> _logger;
        private bool _isBusy;
        private bool _isCurrentPasswordRequiredVisible;
        private bool _isNewPasswordRequiredVisible;
        private bool _isConfirmPasswordRequiredVisible;

        public Visibility IsCurrentPasswordVisible
        {
            get
            {
                return Visibility.Visible;
            }
        }

        public bool IsCurrentPasswordRequiredVisible
        {
            get
            {
                return _isCurrentPasswordRequiredVisible;
            }
            private set
            {
                SetProperty(ref _isCurrentPasswordRequiredVisible, value);
            }
        }

        public bool IsNewPasswordRequiredVisible
        {
            get
            {
                return _isNewPasswordRequiredVisible;
            }
            private set
            {
                SetProperty(ref _isNewPasswordRequiredVisible, value);
            }
        }

        public bool IsConfirmPasswordRequiredVisible
        {
            get
            {
                return _isConfirmPasswordRequiredVisible;
            }
            private set
            {
                SetProperty(ref _isConfirmPasswordRequiredVisible, value);
            }
        }

        public RelayCommand ChangePasswordCommand { get; }
        public RelayCommand CancelCommand { get; }

        public ChangePasswordViewModel(
            PlayerSession playerSession, Action onSuccess, Action onCancel)
        {
            _playerSession = playerSession;
            _onSuccess = onSuccess;
            _onCancel = onCancel;

            bool CanChangePassword(object unused)
            {
                return CanSubmit();
            }

            ChangePasswordCommand = new RelayCommand(ExecuteChangePassword, CanChangePassword);

            bool CanCancel()
            {
                return !_isBusy;
            }

            CancelCommand = new RelayCommand(Cancel, CanCancel);
        }

        public void Initialize(
            IDialogService dialogService,
            IAccountClient accountClient,
            ILogger<ChangePasswordViewModel> logger)
        {
            _dialogService = dialogService;
            _logger = logger;
            _accountClient = accountClient;
            ChangePasswordCommand.RaiseCanExecuteChanged();
        }

        private bool CanSubmit()
        {
            return _accountClient != null && !_isBusy && _playerSession.HasAccountSession;
        }

        private void Cancel()
        {
            if (!_isBusy)
            {
                _onCancel();
            }
        }

        private void ExecuteChangePassword(object parameter)
        {
            if (!CanSubmit())
            {
                return;
            }

            if (!(parameter is PasswordBox[] passwordBoxes) || !HasPasswordInputs(passwordBoxes))
            {
                _logger.LogError("Password boxes were missing for the password change.");
                return;
            }

            string currentPassword = passwordBoxes[0].Password;
            string newPassword = passwordBoxes[1].Password;
            string confirmPassword = passwordBoxes[2].Password;
            IsCurrentPasswordRequiredVisible = string.IsNullOrWhiteSpace(currentPassword);
            IsNewPasswordRequiredVisible = string.IsNullOrWhiteSpace(newPassword);
            IsConfirmPasswordRequiredVisible = string.IsNullOrWhiteSpace(confirmPassword);

            if (IsCurrentPasswordRequiredVisible || IsNewPasswordRequiredVisible
                || IsConfirmPasswordRequiredVisible)
            {
                return;
            }

            if (newPassword != confirmPassword)
            {
                _dialogService.ShowDialog(FailureDialogs.Create(
                    DialogType.Warning,
                    "MessageAccount_msgIncorrectPasswordTitle",
                    "MessageAccount_msgIncorrectPassword"));
                return;
            }

            StartPasswordChange(passwordBoxes, currentPassword, newPassword);
        }

        private static bool HasPasswordInputs(PasswordBox[] boxes)
        {
            return boxes.Length == RequiredPasswordBoxes && !Array.Exists(boxes, IsMissing);
        }

        private static bool IsMissing(PasswordBox box)
        {
            return box == null;
        }

        private void StartPasswordChange(
            PasswordBox[] passwordBoxes, string currentPassword, string newPassword)
        {
            string sessionKey = _playerSession.SessionKey;

            bool ChangePassword(
                (string SessionKey, string CurrentPassword, string NewPassword) request)
            {
                _accountClient.ChangePassword(
                    request.SessionKey, request.CurrentPassword, request.NewPassword);
                return true;
            }

            void CompleteChange(bool completed,
                (string SessionKey, string CurrentPassword, string NewPassword) request)
            {
                Complete(passwordBoxes, request.SessionKey);
            }

            void FailChange(Exception error,
                (string SessionKey, string CurrentPassword, string NewPassword) request)
            {
                HandleFailure(error, request.SessionKey);
            }

            BackgroundJob<(string SessionKey,
                string CurrentPassword, string NewPassword), bool> job =
                new BackgroundJob<(string SessionKey,
                    string CurrentPassword, string NewPassword), bool>(
                    ChangePassword,
                    (sessionKey, currentPassword, newPassword),
                    CompleteChange,
                    FailChange);
            SetBusy(true);
            BackgroundWork.Start(job);
        }

        private void Complete(PasswordBox[] passwordBoxes, string sessionKey)
        {
            if (_playerSession.SessionKey != sessionKey)
            {
                SetBusy(false);
                return;
            }

            foreach (PasswordBox passwordBox in passwordBoxes)
            {
                passwordBox.Clear();
            }

            void FinishChange()
            {
                SetBusy(false);
                if (_playerSession.SessionKey != sessionKey)
                {
                    return;
                }

                _onSuccess();
            }

            _dialogService.ShowDialog(new DialogRequest
            {
                Type = DialogType.Success,
                TitleKey = "MessageAccount_msgPasswordChangedTitle",
                MessageKey = "MessageAccount_msgPasswordChanged",
                OnAccept = FinishChange
            });
        }

        private void HandleFailure(Exception error, string sessionKey)
        {
            SetBusy(false);
            if (_playerSession.SessionKey != sessionKey)
            {
                return;
            }

            if (FailureDialogs.IsConnectionFailure(error))
            {
                _logger.LogWarning(error,
                    "Password change outcome unknown. Transport: {ErrorType}.",
                    error.GetType().Name);
                DialogRequest outcome = FailureDialogs.Create(DialogType.Warning,
                    "Global_msgConnectionErrorTitle",
                        "MessageAccount_msgPasswordChangeOutcomeUnknown");
                outcome.OnAccept = _onCancel;
                outcome.OnCancel = _onCancel;
                _dialogService.ShowDialog(outcome);
                return;
            }

            DialogRequest dialog = AccountFailureDialogs.ForPasswordChange(error, _logger);
            _dialogService.ShowDialog(dialog);
        }

        private void SetBusy(bool isBusy)
        {
            _isBusy = isBusy;
            ChangePasswordCommand.RaiseCanExecuteChanged();
            CancelCommand.RaiseCanExecuteChanged();
        }
    }
}
