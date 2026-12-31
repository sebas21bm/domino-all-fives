using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFives.Client.WPF.ViewModels.Base;
using DominoAllFivesService;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    public class RankingsViewModelTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;

        [OneTimeSetUp]
        public void StartDispatcher()
        {
            WpfTestHost.EnsureStarted();
        }

        [Test]
        public void LoadRanking_GuestSession_ShowsLeaderboardWithoutRequestingPosition()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.StartGuest(Guid.NewGuid(), "GUEST_7", "guest-session", -7);
            RankingClient client = new RankingClient
            {
                TopRanking = new List<RankingEntry>
                {
                    new RankingEntry
                    {
                        Rank = 1,
                        Username = "leader",
                        GamesWon = 20,
                        Picture = new ProfilePicture()
                    }
                }
            };
            DialogService dialogs = new DialogService();
            ProfilePictureImageService pictures = new ProfilePictureImageService(
                NullLogger<ProfilePictureImageService>.Instance);
            RankingsViewModel viewModel = new RankingsViewModel(session);

            // Act
            viewModel.Initialize(new NavigationService(), client, pictures, dialogs);

            bool HasRankingsOnUi()
            {
                return WpfTestHost.Invoke(HasRankings);
            }

            bool HasRankings()
            {
                return viewModel.Leaderboard.Count > 0;
            }

            bool loaded = SpinWait.SpinUntil(
                HasRankingsOnUi,
                CompletionTimeoutMilliseconds);

            // Assert
            Assert.That(new object[]
            {
                loaded,
                viewModel.Leaderboard.Select(
                    player => (player.Rank, player.Username, player.StatisticValue)),
                viewModel.ShowPersonalRank,
                viewModel.CurrentPlayerRank,
                client.Calls,
                dialogs.Requests.Count
            }, Is.EqualTo(new object[]
            {
                true,
                new[] { (1, "leader", 20) },
                false,
                string.Empty,
                new[] { "top" },
                0
            }));
        }

        [TestCase(7, "7")]
        [TestCase(12, "12")]
        [TestCase(0, "-")]
        public void LoadRanking_AvailablePosition_ComposesPositionWithLeaderboard(int position,
            string displayedPosition)
        {
            // Arrange
            List<RankingEntry> ranking = new List<RankingEntry>();
            RankingClient rankingClient = new RankingClient
            {
                TopRanking = ranking,
                Position = position
            };
            DialogService dialogs = new DialogService();
            // Act
            RankingsViewModel viewModel = CreateViewModel(rankingClient, dialogs, true);
            // Assert
            Assert.That(new object[]
            {
                viewModel.ShowPersonalRank,
                viewModel.CurrentPlayerRank,
                rankingClient.Calls,
                dialogs.Requests.Count
            }, Is.EqualTo(new object[]
            {
                true,
                displayedPosition,
                new[] { "top", "position:42" },
                0
            }));
        }

        [Test]
        public void LoadRanking_PositionUnavailable_DoesNotPublishPartialLeaderboard()
        {
            // Arrange
            List<RankingEntry> ranking = new List<RankingEntry>
            {
                new RankingEntry
                {
                    Rank = 1,
                    Username = "leader",
                    GamesWon = 20
                }
            };
            RankingClient rankingClient = new RankingClient
            {
                TopRanking = ranking,
                PositionError = new CommunicationException()
            };
            DialogService dialogs = new DialogService();
            // Act
            RankingsViewModel viewModel = CreateViewModel(rankingClient, dialogs, true);
            // Assert
            Assert.That(viewModel.Leaderboard, Is.Empty);
            Assert.That(viewModel.CurrentPlayerRank, Is.Empty);
            Assert.That(dialogs.Requests.Count, Is.EqualTo(1));
            Assert.That(dialogs.Requests[0].MessageKey, Is.EqualTo("Global_msgConnectionError"));
            Assert.That(rankingClient.Calls, Is.EqualTo(new[] { "top", "position:42" }));
        }

        [Test]
        public void LoadRanking_UnauthenticatedSession_DoesNotCallRankingService()
        {
            // Arrange
            RankingClient rankingClient = new RankingClient();
            DialogService dialogs = new DialogService();
            // Act
            RankingsViewModel viewModel = CreateViewModel(rankingClient, dialogs, false);
            // Assert
            Assert.That(rankingClient.Calls, Is.Empty);
            Assert.That(dialogs.Requests, Is.Empty);
            Assert.That(viewModel.Leaderboard, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LoadRanking_InvalidRanking_ShowsErrorWithoutRequestingPosition(bool nullEntry)
        {
            // Arrange
            RankingClient client = new RankingClient();
            if (nullEntry)
            {
                client.TopRanking = new List<RankingEntry> { null };
            }

            DialogService dialogs = new DialogService();

            // Act
            RankingsViewModel model = CreateViewModel(client, dialogs, true);

            // Assert
            Assert.That((client.Calls.Single(), model.Leaderboard.Count,
                dialogs.Requests.Single().MessageKey),
                Is.EqualTo(("top", 0, "Global_msgDefaultError")));
        }

        [Test]
        public void Initialize_AuthenticatedSession_LoadsRankingAfterConstruction()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            session.Start(42, "player");
            RankingClient client = new RankingClient
            {
                TopRanking = new List<RankingEntry>(),
                Position = 7
            };
            DialogService dialogs = new DialogService();
            ProfilePictureImageService pictures = new ProfilePictureImageService(
                NullLogger<ProfilePictureImageService>.Instance);
            NavigationService navigation = new NavigationService();
            RankingsViewModel viewModel = new RankingsViewModel(session);
            // Assert
            Assert.That(client.Calls, Is.Empty);
            // Act
            viewModel.Initialize(navigation, client, pictures, dialogs);
            WaitForRanking(viewModel, dialogs);
            // Assert
            Assert.That(client.Calls, Is.EqualTo(new[] { "top", "position:42" }));
            Assert.That(viewModel.CurrentPlayerRank, Is.EqualTo("7"));
        }

        [Test]
        public void Factory_AuthenticatedSession_ReturnsInitializedPagesAndModal()
        {
            // Arrange
            NavigationService navigation = new NavigationService();
            PlayerSession session = new PlayerSession();
            session.Start(42, "player");
            RankingClient client = new RankingClient
            {
                TopRanking = new List<RankingEntry>(),
                Position = 7
            };
            DialogService dialogs = new DialogService();
            using (ViewModelFactory factory = new ViewModelFactory(navigation,
                dialogs, new WPF.Services.Wcf.Services.SessionClient(),
                new WPF.Services.Wcf.Services.RegistrationClient(), client,
                new WPF.Services.Wcf.Services.ProfileClient(),
                new WPF.Services.Wcf.Services.AccountClient(), session,
                new ProfilePictureImageService(
                    NullLogger<ProfilePictureImageService>.Instance)))
            {
                // Act
                HomePageViewModel home = factory.Create<HomePageViewModel>();
                home.ShowLoginCommand.Execute(null);
                // Assert
                Assert.That(home.IsModalVisible, Is.True);
                Assert.That(home.CurrentModal, Is.TypeOf<LoginViewModel>());
                // Arrange
                LoginViewModel login = (LoginViewModel)home.CurrentModal;
                // Act
                login.LoginCommand.Execute(null);
                // Assert
                Assert.That(login.IsEmailRequiredVisible, Is.True);
                Assert.That(login.GoToRegisterCommand.CanExecute(null), Is.True);
                // Act
                login.GoToRegisterCommand.Execute(null);
                // Assert
                Assert.That(home.CurrentModal, Is.TypeOf<RegisterAccountViewModel>());
                RegisterAccountViewModel registration = (RegisterAccountViewModel)home.CurrentModal;
                Assert.That(registration.RegisterCommand.CanExecute(null), Is.True);
                // Act
                registration.CancelCommand.Execute(null);
                // Assert
                Assert.That(home.CurrentModal, Is.TypeOf<LoginViewModel>());
                // Act
                ((LoginViewModel)home.CurrentModal).CancelCommand.Execute(null);
                // Assert
                Assert.That(home.CurrentModal, Is.Null);
                Assert.That(home.IsModalVisible, Is.False);
                // Act
                MainMenuViewModel mainMenu = factory.Create<MainMenuViewModel>();
                // Assert
                Assert.That(mainMenu.Username, Is.EqualTo("player"));
                // Act
                RankingsViewModel rankings = factory.Create<RankingsViewModel>();
                WaitForRanking(rankings, dialogs);
                // Assert
                Assert.That(rankings.CurrentPlayerRank, Is.EqualTo("7"));
                // Act
                factory.Create<CreateGameViewModel>().GoBackCommand.Execute(null);
                factory.Create<JoinGameViewModel>().GoBackCommand.Execute(null);
                factory.Create<EditProfileViewModel>().GoBackCommand.Execute(null);
                factory.Create<FriendsViewModel>().GoBackCommand.Execute(null);
                factory.Create<GameSettingsViewModel>().GoBackCommand.Execute(null);
                factory.Create<HowToPlayViewModel>().NavigateBackCommand.Execute(null);
                factory.Create<MatchHistoryViewModel>().GoBackCommand.Execute(null);
                factory.Create<ProfileViewModel>().GoBackCommand.Execute(null);
                // Assert
                Assert.That(navigation.BackCalls, Is.EqualTo(7));
                Assert.That(navigation.LastRefreshedViewModel,
                    Is.EqualTo(typeof(MainMenuViewModel)));

                void CreateLobbyPage()
                {
                    factory.Create<LobbyViewModel>();
                }

                Assert.Throws<InvalidOperationException>(CreateLobbyPage);
            }
        }

        [Test]
        public void MainWindow_Initialize_SetsNavigationAndPreservesDialogService()
        {
            // Arrange
            NavigationService navigation = new NavigationService();
            MainWindowViewModel shell = new MainWindowViewModel();
            // Act
            shell.Initialize(navigation);
            // Assert
            Assert.That(shell.Navigation, Is.SameAs(navigation));
            Assert.That(shell.DialogService, Is.Not.Null);
        }

        private static RankingsViewModel CreateViewModel(RankingClient client,
            DialogService dialogs, bool authenticated)
        {
            PlayerSession session = new PlayerSession();
            if (authenticated)
            {
                session.Start(42, "player");
            }

            RankingsViewModel viewModel = new RankingsViewModel(session);
            viewModel.Initialize(new NavigationService(), client,
                new ProfilePictureImageService(NullLogger<ProfilePictureImageService>.Instance),
                    dialogs);
            if (authenticated)
            {
                WaitForRanking(viewModel, dialogs);
            }
            return viewModel;
        }

        private static void WaitForRanking(
            RankingsViewModel viewModel,
            DialogService dialogs)
        {
            bool HasDialogOnUi()
            {
                return WpfTestHost.Invoke(HasDialog);
            }

            bool HasDialog()
            {
                return dialogs.Requests.Count > 0
                    || !string.IsNullOrEmpty(viewModel.CurrentPlayerRank);
            }

            bool completed = SpinWait.SpinUntil(
                HasDialogOnUi,
                CompletionTimeoutMilliseconds);
            Assert.That(completed, Is.True, "The ranking continuation did not complete.");
        }

        private sealed class RankingClient : IRankingClient
        {
            public List<RankingEntry> TopRanking { get; set; }
            public int Position { get; set; }
            public Exception PositionError { get; set; }
            public List<string> Calls { get; } = new List<string>();

            public List<RankingEntry> GetTopWinsRanking()
            {
                Calls.Add("top");
                return TopRanking;
            }

            public int GetWinsRankingPositionById(int playerId)
            {
                Calls.Add("position:" + playerId);
                if (PositionError != null)
                {
                    throw PositionError;
                }

                return Position;
            }
        }

        private sealed class DialogService : IDialogService
        {
            public List<DialogRequest> Requests { get; } = new List<DialogRequest>();

            public void ShowDialog(DialogRequest request)
            {
                Requests.Add(request);
            }
        }

        private sealed class NavigationService : IFrameNavigationService
        {
            public int BackCalls { get; private set; }
            public Type LastRefreshedViewModel { get; private set; }

            public bool CanGoBack
            {
                get
                {
                    return false;
                }
            }

            public void NavigateTo<TViewModel>()
                where TViewModel : ViewModelBase
            {
            }

            public void NavigateTo<TViewModel>(object parameter)
                where TViewModel : ViewModelBase
            {
            }

            public void GoBackToRefresh<TViewModel>()
                where TViewModel : ViewModelBase
            {
                LastRefreshedViewModel = typeof(TViewModel);
            }

            public void NavigateAsRoot<TViewModel>()
                where TViewModel : ViewModelBase
            {
            }

            public void GoBack()
            {
                BackCalls++;
            }
        }
    }
}
