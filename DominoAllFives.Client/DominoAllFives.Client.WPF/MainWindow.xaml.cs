using System;
using DominoAllFives.Client.WPF.Localization;
using System.ComponentModel;
using System.Windows;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Threading;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Client.WPF
{
    public partial class MainWindow : Window
    {
        private readonly ILogger<MainWindow> _logger =
            LoggerFactoryProvider.CreateLogger<MainWindow>();
        private ViewModelFactory _viewModelFactory;

        private bool _closingStarted;
        private bool _closingCompleted;

        public MainWindow()
        {
            InitializeComponent();

            try
            {
                InitializeApplication();
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(
                    ex,
                    "An error occurred while initializing the application.");

                MessageBox.Show(
                    LanguageManager.Instance["Global_msgStartup"],
                    LanguageManager.Instance["Global_msgDefaultErrorTitle"],
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Application.Current.Shutdown();
                return;
            }

            Closing += OnWindowClosing;
        }

        private void InitializeApplication()
        {
            FrameNavigationService navigationService = new FrameNavigationService(mainFrame);
            PlayerSession playerSession = new PlayerSession();
            ProfilePictureImageService profilePictureImageService =
                new ProfilePictureImageService(
                    LoggerFactoryProvider.CreateLogger<ProfilePictureImageService>());

            MainWindowViewModel mainWindowViewModel = new MainWindowViewModel();
            mainWindowViewModel.Initialize(navigationService);

            _viewModelFactory =
                new ViewModelFactory(
                    navigationService,
                    mainWindowViewModel.DialogService,
                    new SessionClient(),
                    new RegistrationClient(),
                    new RankingClient(),
                    new ProfileClient(),
                    new AccountClient(),
                    playerSession,
                    profilePictureImageService);

            navigationService.SetViewModelFactory(_viewModelFactory);

            DataContext = mainWindowViewModel;

            navigationService.NavigateTo<HomePageViewModel>();
        }

        private void OnWindowClosing(object sender, CancelEventArgs eventArgs)
        {
            if (_closingCompleted)
            {
                return;
            }

            eventArgs.Cancel = true;

            if (_closingStarted)
            {
                return;
            }

            _closingStarted = true;

            string sessionKey = _viewModelFactory.StopSessionMonitoring();
            BackgroundWork.Start(
                new BackgroundJob<string, bool>(
                    DisposeServices,
                    sessionKey,
                    OnServicesDisposed,
                    OnDisposeFailed));
        }

        private bool DisposeServices(string sessionKey)
        {
            _viewModelFactory.Dispose();
            return true;
        }

        private void OnServicesDisposed(bool result, string sessionKey)
        {
            StartShutdownLogout(sessionKey);
        }

        private void CompleteClose(bool result, string sessionKey)
        {
            _closingCompleted = true;
            Close();
        }

        private void OnDisposeFailed(
            Exception error,
            string sessionKey)
        {
            _logger.LogError(
                error,
                "An error occurred while disposing application services.");

            StartShutdownLogout(sessionKey);
        }

        private void StartShutdownLogout(string sessionKey)
        {
            if (sessionKey == null)
            {
                CompleteClose(true, null);
                return;
            }

            BackgroundWork.Start(new BackgroundJob<string, bool>(
                LogoutOnWorker, sessionKey, CompleteClose, OnShutdownLogoutFailed));
        }

        private bool LogoutOnWorker(string sessionKey)
        {
            _viewModelFactory.LogoutOnShutdown(sessionKey);
            return true;
        }

        private void OnShutdownLogoutFailed(Exception error, string sessionKey)
        {
            _logger.LogWarning(error, "An error occurred while ending the session at shutdown.");
            CompleteClose(false, sessionKey);
        }
    }
}
