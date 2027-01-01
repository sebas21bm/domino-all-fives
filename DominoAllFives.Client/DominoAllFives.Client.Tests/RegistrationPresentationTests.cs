using System.Threading;
using System.Windows.Controls;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public sealed class RegistrationPresentationTests
    {
        private PlayerSession _session;
        private MainWindowViewModel _window;
        private int _successes;
        private int _cancellations;

        [SetUp]
        public void SetUp()
        {
            _session = new PlayerSession();
            _window = new MainWindowViewModel();
            _successes = 0;
            _cancellations = 0;
        }

        [Test]
        public void Register_EmptyFields_ShowsRequiredIndicatorsWithoutStartingSession()
        {
            // Arrange
            RegisterAccountViewModel viewModel = CreateViewModel();
            PasswordBox[] passwords = { new PasswordBox(), new PasswordBox() };
            // Act
            viewModel.RegisterCommand.Execute(passwords);

            // Assert
            Assert.That(new object[]
            {
                viewModel.IsUsernameRequiredVisible, viewModel.IsEmailRequiredVisible,
                viewModel.IsPasswordRequiredVisible, viewModel.IsConfirmPasswordRequiredVisible,
                viewModel.RegisterCommand.CanExecute(passwords), _session.IsAuthenticated,
                _window.IsDialogVisible, _successes
            }, Is.EqualTo(new object[]
            {
                true, true, true, true, true, false, false, 0
            }));
        }

        [Test]
        public void Register_DifferentPasswords_ShowsLocalizedWarningWithoutStartingSession()
        {
            // Arrange
            RegisterAccountViewModel viewModel = CreateViewModel();
            viewModel.Username = "player";
            viewModel.Email = "player@gmail.com";
            PasswordBox[] passwords =
            {
                new PasswordBox
                {
                    Password = "StrongPass1!"
                },
                new PasswordBox
                {
                    Password = "Different1!"
                }
            };
            // Act
            viewModel.RegisterCommand.Execute(passwords);

            // Assert
            Assert.That(new object[]
            {
                _window.IsDialogVisible, _window.CurrentDialogViewModel.Message,
                viewModel.RegisterCommand.CanExecute(passwords), _session.IsAuthenticated, _successes
            }, Is.EqualTo(new object[]
            {
                true, LanguageManager.Instance["MessageAccount_msgIncorrectPassword"], true, false, 0
            }));
        }

        [Test]
        public void Cancel_IdleRegistration_InvokesNavigationWithoutChangingSession()
        {
            // Arrange
            RegisterAccountViewModel viewModel = CreateViewModel();
            // Act
            viewModel.CancelCommand.Execute(null);

            // Assert
            Assert.That(new object[]
            {
                _cancellations, _successes, _session.IsAuthenticated
            }, Is.EqualTo(new object[]
            {
                1, 0, false
            }));
        }

        [Test]
        public void Register_ConfirmedFields_OpensVerificationWithoutStartingSession()
        {
            // Arrange
            RegisterAccountViewModel viewModel = CreateViewModel();
            viewModel.Username = " phase-one ";
            viewModel.Email = " test@example.invalid ";
            string password = System.Guid.NewGuid().ToString("N") + "Aa1!";
            PasswordBox[] passwords =
            {
                new PasswordBox
                {
                    Password = password
                },
                new PasswordBox
                {
                    Password = password
                }
            };

            // Act
            viewModel.RegisterCommand.Execute(passwords);

            // Assert
            Assert.That(new object[]
            {
                _successes, _session.IsAuthenticated
            }, Is.EqualTo(new object[]
            {
                1, false
            }));
        }

        [Test]
        public void RecoverAccount_SendCode_PassesTrimmedAddressWithoutStartingSession()
        {
            // Arrange
            string requestedAddress = null;

            void RecordAddress(string email)
            {
                requestedAddress = email;
            }

            RecoverAccountViewModel viewModel = new RecoverAccountViewModel(
                RecordAddress, OnCancel)
            {
                Email = " account@example.invalid "
            };

            // Act
            viewModel.SendCodeCommand.Execute(null);

            // Assert
            Assert.That((requestedAddress,
                _session.IsAuthenticated), Is.EqualTo(("account@example.invalid", false)));
        }

        private RegisterAccountViewModel CreateViewModel()
        {
            RegisterAccountViewModel viewModel = new RegisterAccountViewModel(OnSuccess, OnCancel);
            viewModel.Initialize(_window.DialogService);
            return viewModel;
        }

        private void OnSuccess(AccountRegistration registration)
        {
            _successes++;
        }

        private void OnCancel()
        {
            _cancellations++;
        }
    }
}
