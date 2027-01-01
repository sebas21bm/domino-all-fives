using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading;
using System.Windows.Media;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.ViewModels;
using MatchService;
using NUnit.Framework;

namespace DominoAllFives.Client.Tests
{
    [TestFixture, NonParallelizable]
    public sealed class MatchBackgroundTests
    {
        private const int CompletionTimeoutMilliseconds = 5000;

        [OneTimeSetUp]
        public void StartDispatcher()
        {
            WpfTestHost.EnsureStarted();
        }

        [Test]
        public void PeriodicCheck_Pending_KeepsBackEnabledAndSerializesLeave()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            MatchViewModel model = CreateModel(client, navigation);
            try
            {
                InitializeModel(model);
                client.BlockedOperation = MatchWorkerOperation.GetMatch;
                if (!client.WorkEntered.Wait(TimeSpan.FromSeconds(8)))
                {
                    throw new TimeoutException("Timed out waiting for the worker.");
                }

                // Act
                bool couldLeave = CanLeave(model);
                LeaveMatch(model);
                int callsBeforeRelease = client.LeaveCalls;
                client.ReleaseWork.Set();

                bool HasReturnedToMenu()
                {
                    return IsAtRoot(navigation);
                }

                WaitUntil(HasReturnedToMenu);

                // Assert
                Assert.That(new object[]
                {
                    couldLeave, callsBeforeRelease, client.LeaveCalls
                }, Is.EqualTo(new object[]
                {
                    true, 0, 1
                }));
            }
            finally
            {
                client.ReleaseWork.Set();
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Initialize_PendingCall_KeepsUiResponsiveAndPreventsOverlappingRequests()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient
            {
                BlockedOperation = MatchWorkerOperation.Open
            };
            MatchViewModel model = CreateModel(client);
            int uiThreadId = ReadThreadId();
            try
            {
                // Act
                WpfTestHost.Invoke(model.Initialize);
                WaitFor(client.WorkEntered);
                bool isStarting = IsStarting(model);
                WpfTestHost.Invoke(model.Initialize);
                Reconnect(model);
                bool canReconnect = CanReconnect(model);
                client.ReleaseWork.Set();
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    canReconnect, isStarting, client.OpenCalls, client.WorkerThreadId != uiThreadId,
                    CountTiles(model), IsStarting(model)
                }, Is.EqualTo(new object[]
                {
                    false, true, 1, true, 1, false
                }));
            }
            finally
            {
                client.ReleaseWork.Set();
                DisposeModel(model, client);
            }
        }

        [TestCase(typeof(TimeoutException))]
        [TestCase(typeof(CommunicationException))]
        [TestCase(typeof(InvalidOperationException))]
        public void Initialize_FailedCall_ReportsErrorAndAllowsRetry(Type errorType)
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient
            {
                OpenError = (Exception)Activator.CreateInstance(errorType)
            };
            MatchViewModel model = CreateModel(client);
            try
            {
                // Act
                WpfTestHost.Invoke(model.Initialize);
                WaitUntilReady(model);
                bool showAlert = errorType != typeof(InvalidOperationException);

                string ReadFailureMessage()
                {
                    return showAlert ? model.ConnectionMessage : model.Status;
                }

                string failure = WpfTestHost.Invoke(ReadFailureMessage);
                bool hadAlert = HasConnectionAlert(model);
                client.OpenError = null;
                if (showAlert)
                {
                    Reconnect(model);
                }
                else
                {
                    WpfTestHost.Invoke(model.Initialize);
                }
                WaitUntilReady(model);
                bool hadFailure = !string.IsNullOrEmpty(failure);
                int openCalls = client.OpenCalls;
                int tileCount = CountTiles(model);

                string ReadStatus()
                {
                    return model.Status;
                }

                // Assert
                Assert.That(new object[]
                {
                    hadAlert, hadFailure, openCalls, tileCount, WpfTestHost.Invoke(ReadStatus)
                }, Is.EqualTo(new object[]
                {
                    showAlert, true, 2, 1, string.Empty
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Reconnect_ChannelLoss_ConfirmsSameVersionAndPreventsDoubleClick()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);
                SelectFirstTile(model);

                // Act
                bool couldPlay = CanPlay(model);
                bool couldReconnect = CanReconnect(model);

                client.Disconnect();

                bool HasAlertOnUi()
                {
                    return HasConnectionAlert(model);
                }

                WaitUntil(HasAlertOnUi);
                int retainedTiles = CountTiles(model);
                bool playWhileOffline = CanPlay(model);

                bool CanDraw()
                {
                    return model.DrawCommand.CanExecute(null);
                }

                bool drawWhileOffline = WpfTestHost.Invoke(CanDraw);

                bool CanPass()
                {
                    return model.PassCommand.CanExecute(null);
                }

                bool passWhileOffline = WpfTestHost.Invoke(CanPass);
                string alert = ReadConnectionMessage(model);
                client.BlockedOperation = MatchWorkerOperation.GetMatch;
                Reconnect(model);
                WaitFor(client.WorkEntered);
                bool messageChanged = ReadConnectionMessage(model) != alert;
                bool retryWhileConnecting = CanReconnect(model);
                Reconnect(model);

                client.ReleaseWork.Set();
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    (couldPlay, couldReconnect),
                    (retainedTiles, playWhileOffline, drawWhileOffline, passWhileOffline),
                    (messageChanged, retryWhileConnecting),
                    (client.OpenCalls, HasConnectionAlert(model), CanPlay(model))
                }, Is.EqualTo(new object[]
                {
                    (true, false), (1, false, false, false), (true, false), (2, false, true)
                }));
            }
            finally
            {
                client.ReleaseWork.Set();
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Reconnect_MismatchedVersions_KeepsAlertUntilFreshMatchingPair()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient
            {
                View = MatchWorkerClient.CreateView(2)
            };
            MatchViewModel model = CreateModel(client);
            try
            {

                // Act
                InitializeModel(model);
                int initialQueries = client.GetMatchCalls;

                Reconnect(model);
                WaitUntilReady(model);
                bool alertAfterRetry = HasConnectionAlert(model);
                int handCount = ReadHand(model).Count;
                bool canRetry = CanReconnect(model);

                client.Hand = MatchWorkerClient.CreateHand(2);
                Reconnect(model);
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    initialQueries, alertAfterRetry, handCount, canRetry, HasConnectionAlert(model),
                    CountTiles(model)
                }, Is.EqualTo(new object[]
                {
                    8, true, 0, true, false, 1
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Reconnect_AfterLostPlayReply_RecoversFinalResultWithoutReplaying()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);
                client.PlayError = new TimeoutException("The play response was lost.");
                SelectFirstTile(model);

                // Act
                Play(model);
                WaitUntilReady(model);
                bool alertAfterPlay = HasConnectionAlert(model);

                MatchView terminal = MatchWorkerClient.CreateView(2);
                terminal.Phase = MatchStatus.Completed;
                terminal.CurrentPlayerId = null;
                terminal.Result = new MatchResult
                {
                    Phase = terminal.Phase,
                    Version = terminal.Version,
                    Scores = terminal.Scores,
                    WinnerIds = new List<int> { 1 }
                };
                client.View = terminal;
                client.Hand = MatchWorkerClient.CreateHand(2);
                client.Hand.Tiles.Clear();
                Reconnect(model);
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    alertAfterPlay, client.PlayCalls, IsResultVisible(model), HasConnectionAlert(model),
                    ReadHand(model).Count
                }, Is.EqualTo(new object[]
                {
                    true, 1, true, false, 0
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Reconnect_ExpiredMatch_ReturnsToMenuWithoutReplaying()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            MatchViewModel model = CreateModel(client, navigation);
            try
            {
                InitializeModel(model);

                // Act
                client.Disconnect();

                bool HasAlertOnUi()
                {
                    return HasConnectionAlert(model);
                }

                WaitUntil(HasAlertOnUi);
                client.OpenError = new FaultException<MatchIssue>(MatchIssue.MatchNotFound);

                Reconnect(model);

                bool HasReturnedToMenu()
                {
                    return IsAtRoot(navigation);
                }

                WaitUntil(HasReturnedToMenu);

                // Assert
                Assert.That(new object[]
                {
                    client.PlayCalls, client.LeaveCalls
                }, Is.EqualTo(new object[]
                {
                    0, 0
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Continue_AfterSavedMatchAndConnectionLoss_ReturnsLocally()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            MatchViewModel model = CreateModel(client, navigation);
            try
            {
                InitializeModel(model);
                MatchView final = MatchWorkerClient.CreateView(2);
                final.Phase = MatchStatus.Completed;
                final.Result = new MatchResult
                {
                    Phase = final.Phase,
                    Version = final.Version,
                    Scores = final.Scores,
                    WinnerIds = new List<int> { 1 },
                    SaveStatus = MatchSaveStatus.Saved
                };

                // Act
                client.Emit(final, MatchWorkerClient.CreateHand(2));

                bool HasResultOnUi()
                {
                    return IsResultVisible(model);
                }

                WaitUntil(HasResultOnUi);

                client.Disconnect();
                LeaveMatch(model);

                // Assert
                Assert.That(new object[]
                {
                    CountNavigations(navigation), HasConnectionAlert(model), client.LeaveCalls,
                    client.OpenCalls
                }, Is.EqualTo(new object[]
                {
                    1, false, 0, 1
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [Test]
        public void VerifyConnection_MissingCancellationCallback_ReplacesRoundSummary()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);
                MatchView round = MatchWorkerClient.CreateView(2);
                round.LastRound = new RoundResult
                {
                    Version = 2,
                    RoundNumber = 1,
                    ClosedBoard = client.View.Board,
                    Scores = new List<PlayerScore>(),
                    RevealedHands = new List<PlayerHand>()
                };
                client.Emit(round, MatchWorkerClient.CreateHand(2));

                bool HasSummaryOnUi()
                {
                    return IsSummaryVisible(model);
                }

                WaitUntil(HasSummaryOnUi);

                // Act
                MatchView cancelled = MatchWorkerClient.CreateView(3);
                cancelled.Phase = MatchStatus.Cancelled;
                cancelled.CurrentPlayerId = null;
                cancelled.Result = new MatchResult
                {
                    Phase = cancelled.Phase,
                    Version = 3,
                    Scores = cancelled.Scores,
                    WinnerIds = new List<int>()
                };
                client.View = cancelled;
                client.Hand = MatchWorkerClient.CreateHand(3);

                bool HasCancellationOnUi()
                {
                    return WpfTestHost.Invoke(IsCancelled);
                }

                bool IsCancelled()
                {
                    return model.IsMatchCancelled;
                }

                if (!SpinWait.SpinUntil(HasCancellationOnUi, TimeSpan.FromSeconds(9)))
                {
                    throw new TimeoutException("Timed out waiting for HasCancellationOnUi.");
                }

                // Assert
                Assert.That(new object[]
                {
                    IsSummaryVisible(model), client.PlayCalls
                }, Is.EqualTo(new object[]
                {
                    false, 0
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Reconnect_DuringRoundSummary_DoesNotReplayTheSameClosure(bool manual)
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);
                MatchView nextRound = MatchWorkerClient.CreateView(2);
                nextRound.RoundNumber = 2;
                nextRound.LastRound = new RoundResult
                {
                    Version = 2,
                    RoundNumber = 1,
                    Scores = new List<PlayerScore>(),
                    RevealedHands = new List<PlayerHand>(),
                    ClosedBoard = client.View.Board
                };
                client.View = nextRound;
                client.Hand = MatchWorkerClient.CreateHand(2);
                client.Hand.Tiles[0].TileId = 8;
                client.Emit(nextRound, client.Hand);

                bool HasSummaryOnUi()
                {
                    return IsSummaryVisible(model);
                }

                WaitUntil(HasSummaryOnUi);

                // Act
                client.Disconnect();

                bool HasAlertOnUi()
                {
                    return HasConnectionAlert(model);
                }

                WaitUntil(HasAlertOnUi);

                bool CanContinue()
                {
                    return model.ContinueRoundCommand.CanExecute(null);
                }

                bool couldContinue = WpfTestHost.Invoke(CanContinue);
                if (manual)
                {
                    Reconnect(model);
                }
                else
                {
                    bool HasReopened()
                    {
                        return client.OpenCalls == 2;
                    }

                    if (!SpinWait.SpinUntil(HasReopened, TimeSpan.FromSeconds(9)))
                    {
                        throw new TimeoutException("Timed out waiting for HasReopened.");
                    }
                }
                WaitUntilReady(model);
                bool summaryRestored = IsSummaryVisible(model);

                void ContinueRound()
                {
                    model.ContinueRoundCommand.Execute(null);
                }

                WpfTestHost.Invoke(ContinueRound);

                bool HasUpdatedHandOnUi()
                {
                    return WpfTestHost.Invoke(HasUpdatedHand);
                }

                bool HasUpdatedHand()
                {
                    return model.Hand[0].TileId == 8;
                }

                WaitUntil(HasUpdatedHandOnUi);

                bool alertAfterContinue = HasConnectionAlert(model);
                bool summaryAfterContinue = IsSummaryVisible(model);
                client.Emit(nextRound, client.Hand);

                // Assert
                Assert.That(new object[]
                {
                    couldContinue, summaryRestored, alertAfterContinue, summaryAfterContinue,
                    IsSummaryVisible(model)
                }, Is.EqualTo(new object[]
                {
                    false, true, false, false, false
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [Test]
        public void Play_CallbackDuringPendingCall_PreservesCapturedTileEndAndVersion()
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient
            {
                BlockedOperation = MatchWorkerOperation.Play
            };
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);

                DominoTile ReadFirstTile()
                {
                    return model.Hand[0];
                }

                DominoTile original = WpfTestHost.Invoke(ReadFirstTile);

                DominoTile SelectOriginalTile()
                {
                    return model.SelectedTile = original;
                }

                WpfTestHost.Invoke(SelectOriginalTile);
                // Act
                Play(model);
                WaitFor(client.WorkEntered);
                original.TileId = 99;
                PlayerHand newer = MatchWorkerClient.CreateHand(2);
                newer.Tiles.Clear();
                client.Emit(MatchWorkerClient.CreateView(2), newer);

                bool IsHandEmptyOnUi()
                {
                    return WpfTestHost.Invoke(IsHandEmpty);
                }

                bool IsHandEmpty()
                {
                    return model.Hand.Count == 0;
                }

                WaitUntil(IsHandEmptyOnUi);

                BoardEnd? SelectRightEnd()
                {
                    return model.SelectedEnd = BoardEnd.Right;
                }

                WpfTestHost.Invoke(SelectRightEnd);
                Play(model);
                client.ReleaseWork.Set();
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    client.PlayCalls, client.PlayedTile.TileId,
                    ReferenceEquals(client.PlayedTile, original), client.PlayedEnd, client.PlayedVersion
                }, Is.EqualTo(new object[]
                {
                    1, 1, false, BoardEnd.Left, 1
                }));
            }
            finally
            {
                client.ReleaseWork.Set();
                DisposeModel(model, client);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Play_StaleVersion_QueriesWithoutReplayingOrRepeatingFailedRecovery(
            bool recoveryFails)
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);
                int previousQueries = client.GetMatchCalls;
                client.PlayError = new FaultException<MatchIssue>(MatchIssue.StaleVersion);
                if (recoveryFails)
                {
                    client.QueryError = new FaultException<MatchIssue>(MatchIssue.StaleVersion);
                }

                client.View = MatchWorkerClient.CreateView(2);
                client.Hand = MatchWorkerClient.CreateHand(2);
                client.Hand.Tiles.Clear();
                SelectFirstTile(model);
                // Act
                Play(model);
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    client.PlayCalls, client.GetMatchCalls, CountTiles(model)
                }, Is.EqualTo(new object[]
                {
                    1, previousQueries + 1, recoveryFails ? 1 : 0
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Dispose_PendingSuccessOrFailure_ClosesOnceAfterWorkWithoutLeaving(bool fails)
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient
            {
                BlockedOperation = MatchWorkerOperation.Open,
                OpenError = fails ? new TimeoutException("Test timeout.") : null
            };
            MatchViewModel model = CreateModel(client);
            int uiThreadId = ReadThreadId();
            try
            {
                WpfTestHost.Invoke(model.Initialize);
                WaitFor(client.WorkEntered);
                // Act
                WpfTestHost.Invoke(model.Dispose);
                WpfTestHost.Invoke(model.Dispose);
                bool closedTooEarly = client.DisposeEntered.IsSet;
                client.ReleaseWork.Set();
                WaitFor(client.DisposeEntered);

                // Assert
                Assert.That(new object[]
                {
                    closedTooEarly, client.DisposeCalls, client.LeaveCalls,
                    client.DisposeThreadId != uiThreadId, CountTiles(model), CanReconnect(model)
                }, Is.EqualTo(new object[]
                {
                    false, 1, 0, true, 0, false
                }));
            }
            finally
            {
                client.ReleaseWork.Set();
                DisposeModel(model, client);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Leave_RemoteCompletion_NavigatesOnlyAfterSuccess(bool fails)
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient
            {
                BlockedOperation = MatchWorkerOperation.Leave,
                LeaveError = fails ? new TimeoutException("Test timeout.") : null
            };
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            MatchViewModel model = CreateModel(client, navigation);
            try
            {
                InitializeModel(model);
                // Act
                LeaveMatch(model);
                WaitFor(client.WorkEntered);
                int earlyNavigations = CountNavigations(navigation);
                client.ReleaseWork.Set();
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    earlyNavigations, client.LeaveCalls, CountNavigations(navigation)
                }, Is.EqualTo(new object[]
                {
                    0, 1, fails ? 0 : 1
                }));
            }
            finally
            {
                client.ReleaseWork.Set();
                DisposeModel(model, client);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DrawOrPass_AllowedAction_UsesBackgroundOperation(bool draw)
        {
            // Arrange
            MatchWorkerClient client = new MatchWorkerClient();
            client.View.StockCount = draw ? 1 : 0;
            client.Hand.Tiles.Clear();
            MatchViewModel model = CreateModel(client);
            try
            {
                InitializeModel(model);
                DominoAllFives.Client.WPF.Commands.RelayCommand command =
                    draw ? model.DrawCommand : model.PassCommand;

                void ExecuteCommand()
                {
                    command.Execute(null);
                }

                // Act
                WpfTestHost.Invoke(ExecuteCommand);
                WaitUntilReady(model);

                // Assert
                Assert.That(new object[]
                {
                    client.DrawCalls, client.PassCalls
                }, Is.EqualTo(new object[]
                {
                    draw ? 1 : 0, draw ? 0 : 1
                }));
            }
            finally
            {
                DisposeModel(model, client);
            }
        }

        private static MatchViewModel CreateModel(MatchWorkerClient client,
            MatchWorkerNavigation navigation = null)
        {
            PlayerSession session = new PlayerSession();
            session.Start(1, "Alice", "es-MX", "test-session");
            MatchPlayerDirectory players = new MatchPlayerDirectory(
                new Dictionary<int, string>(),
                new Dictionary<int, ImageSource>());
            MatchNavigation context = new MatchNavigation(1, 0, session, players);

            MatchViewModel CreateOnUi()
            {
                return new MatchViewModel(
                    navigation ?? new MatchWorkerNavigation(), context, client);
            }

            return WpfTestHost.Invoke(CreateOnUi);
        }

        private static void InitializeModel(MatchViewModel model)
        {
            WpfTestHost.Invoke(model.Initialize);
            WaitUntilReady(model);
        }

        private static void DisposeModel(MatchViewModel model, MatchWorkerClient client)
        {
            WpfTestHost.Invoke(model.Dispose);
            WaitFor(client.DisposeEntered);
        }

        private static void WaitUntilReady(MatchViewModel model)
        {
            bool IsReadyOnUi()
            {
                return CanLeave(model);
            }

            WaitUntil(IsReadyOnUi);
        }

        private static void WaitUntil(Func<bool> condition)
        {
            if (!SpinWait.SpinUntil(condition, CompletionTimeoutMilliseconds))
            {
                throw new TimeoutException("The expected match continuation did not complete.");
            }
        }

        private static void WaitFor(ManualResetEventSlim signal)
        {
            if (!signal.Wait(CompletionTimeoutMilliseconds))
            {
                throw new TimeoutException("The expected worker signal did not arrive.");
            }
        }

        private static bool IsStarting(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.IsStarting;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static string ReadConnectionMessage(MatchViewModel model)
        {
            string ReadOnUi()
            {
                return model.ConnectionMessage;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static bool CanPlay(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.PlayCommand.CanExecute(null);
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static List<DominoTile> ReadHand(MatchViewModel model)
        {
            List<DominoTile> ReadOnUi()
            {
                return model.Hand;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static bool IsAtRoot(MatchWorkerNavigation navigation)
        {
            bool ReadOnUi()
            {
                return navigation.RootNavigations == 1;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static bool IsResultVisible(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.IsMatchResultVisible;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static void Reconnect(MatchViewModel model)
        {
            void ExecuteOnUi()
            {
                model.ReconnectCommand.Execute(null);
            }

            WpfTestHost.Invoke(ExecuteOnUi);
        }

        private static bool HasConnectionAlert(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.ShowConnectionAlert;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static bool IsSummaryVisible(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.IsRoundSummaryVisible;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static DominoTile SelectFirstTile(MatchViewModel model)
        {
            DominoTile ReadOnUi()
            {
                return model.SelectedTile = model.Hand[0];
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static void Play(MatchViewModel model)
        {
            void ExecuteOnUi()
            {
                model.PlayCommand.Execute(null);
            }

            WpfTestHost.Invoke(ExecuteOnUi);
        }

        private static int ReadThreadId()
        {
            int ReadOnUi()
            {
                return Thread.CurrentThread.ManagedThreadId;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static int CountTiles(MatchViewModel model)
        {
            int ReadOnUi()
            {
                return model.Hand.Count;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static bool CanReconnect(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.ReconnectCommand.CanExecute(null);
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static void LeaveMatch(MatchViewModel model)
        {
            void ExecuteOnUi()
            {
                model.LeaveCommand.Execute(null);
            }

            WpfTestHost.Invoke(ExecuteOnUi);
        }

        private static int CountNavigations(MatchWorkerNavigation navigation)
        {
            int ReadOnUi()
            {
                return navigation.RootNavigations;
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }

        private static bool CanLeave(MatchViewModel model)
        {
            bool ReadOnUi()
            {
                return model.LeaveCommand.CanExecute(null);
            }

            return WpfTestHost.Invoke(ReadOnUi);
        }
    }
}
