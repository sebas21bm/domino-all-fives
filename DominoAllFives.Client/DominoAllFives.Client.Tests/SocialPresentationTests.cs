using System;
using System.ServiceModel;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using NUnit.Framework;
using FriendsPage = DominoAllFives.Client.WPF.Views.Friends;
using PublicProfilePage = DominoAllFives.Client.WPF.Views.PlayerProfile;

namespace DominoAllFives.Client.Tests
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public sealed class SocialPresentationTests
    {
        [TestCase(AccountIssue.Banned, "Recovery_msgBanned")]
        [TestCase(AccountIssue.RecoveryUnavailable, "Recovery_msgUnavailable")]
        [TestCase(AccountIssue.PlayerNotFound, "Recovery_msgUnknownEmail")]
        public void Recovery_AccountRejected_SelectsSpecificMessage(AccountIssue issue, string expected)
        {
            Assert.That(VerifyEmailViewModel.RecoveryFailureKey(issue), Is.EqualTo(expected));
        }

        [Test]
        public void ModalLayers_CloseInOrder_OnlyRestoreTheirOwnContent()
        {
            WpfTestHost.Invoke(() =>
            {
                // Arrange
                var page = new Button();
                var form = new WPF.Controls.ModalLayer { ContentBelow = page, Visibility = Visibility.Collapsed };
                var frame = new Grid { Children = { page, form } };
                var alert = new WPF.Controls.ModalLayer { ContentBelow = frame, Visibility = Visibility.Collapsed };
                var root = new Grid { Children = { frame, alert } };
                var settings = new System.Windows.Interop.HwndSourceParameters("Modal test") { WindowStyle = 0 };
                using (var source = new System.Windows.Interop.HwndSource(settings))
                {
                    source.RootVisual = root;

                    // Act
                    form.Visibility = Visibility.Visible;
                    alert.Visibility = Visibility.Visible;

                    // Assert
                    Assert.That(frame.IsEnabled, Is.False);
                    Assert.That(form.IsEnabled, Is.False);
                    Assert.That(alert.IsEnabled, Is.True);
                    alert.Visibility = Visibility.Collapsed;
                    Assert.That(form.IsEnabled, Is.True);
                    Assert.That(page.IsEnabled, Is.False);
                    form.Visibility = Visibility.Collapsed;
                    Assert.That(page.IsEnabled, Is.True);
                }
            });
        }

        [TestCase(0, false, false)]
        [TestCase(1048576, true, false)]
        [TestCase(1048577, false, true)]
        [TestCase(3000000, false, true)]
        public void PictureSelection_ChecksLengthBeforeReading(int length, bool accepted, bool tooLarge)
        {
            // Arrange
            using (var stream = new System.IO.MemoryStream(new byte[length]))
            {
                // Act
                var selection = ProfilePictureFileService.ReadSelection(stream, "photo.png");

                // Assert
                Assert.That(selection.IsSuccessful, Is.EqualTo(accepted));
                Assert.That(selection.TooLarge, Is.EqualTo(tooLarge));
                Assert.That(stream.Position, Is.EqualTo(accepted ? length : 0));
            }
        }

        [Test]
        public void ProfilePicture_MissingAndCorruptData_DisplayUnavailableResource()
        {
            WpfTestHost.Invoke(() =>
            {
                // Arrange
                var pictures = new ProfilePictureImageService(new TestLogger<ProfilePictureImageService>());

                // Act
                var missing = pictures.GetProfilePicture(Array.Empty<byte>());
                var corrupt = pictures.GetProfilePicture(new byte[] { 1, 2, 3 });

                // Assert
                Assert.That(missing, Is.SameAs(ProfilePictureImageService.UnavailablePicture));
                Assert.That(missing.PixelWidth, Is.GreaterThan(0));
                Assert.That(corrupt, Is.SameAs(missing));
                var defaultPicture = pictures.GetProfilePicture(null);
                Assert.That(defaultPicture, Is.Not.SameAs(missing));
                Assert.That(defaultPicture.PixelWidth, Is.GreaterThan(0));
            });
        }

        [Test]
        public void SocialPages_UseTheLiveCollectionsAndCommands()
        {
            bool verified = false;

            void ExecuteVerification()
            {
                VerifyPageBindings();
                verified = true;
            }

            WpfTestHost.Invoke(ExecuteVerification);
            Assert.That(verified, Is.True);
        }

        [Test]
        public void FriendsCommand_GuestAndRegisteredSession_RequiresRegisteredSession()
        {
            var session = new PlayerSession();
            var navigation = new MatchWorkerNavigation();
            var dialogs = new MainWindowViewModel().DialogService;
            var lifecycle = new SessionLifecycle(session, new SessionClient(), navigation, dialogs);
            var menu = new MainMenuViewModel(session);
            menu.Initialize(navigation, lifecycle);

            try
            {
                session.StartGuest(Guid.NewGuid(), "Guest", "guest-session", -1);
                Assert.That(menu.ShowHowToPlayCommand.CanExecute(null), Is.True);
                Assert.That(menu.GoToFriendsCommand.CanExecute(null), Is.False);

                session.Start(1, "Player", null, "registered-session");
                Assert.That(menu.GoToFriendsCommand.CanExecute(null), Is.True);
            }
            finally
            {
                lifecycle.StopMonitoring();
            }
        }

        [TestCase(SocialRelationship.None, "Friends_lblRelationshipNone", "Global_btnSendFriendRequest")]
        [TestCase(SocialRelationship.Friends, "Friends_lblRelationshipFriends", "Friends_lblRelationshipFriends")]
        [TestCase(SocialRelationship.Outgoing, "Friends_lblRelationshipOutgoing", "Friends_lblRelationshipOutgoing")]
        [TestCase(SocialRelationship.Incoming, "Friends_lblRelationshipIncoming", "Global_btnAccept")]
        public void SearchRow_Relationship_UsesTheCorrespondingLabel(
            SocialRelationship relationship, string statusKey, string actionKey)
        {
            var row = new SocialPlayerRow(new SocialPlayer
            {
                IdPlayer = 1,
                Username = "Player",
                Relationship = relationship
            }, null);

            Assert.That(row.RelationshipText, Is.EqualTo(LanguageManager.Instance[statusKey]));
            Assert.That(SocialRelationshipLabels.RequestAction(relationship), Is.EqualTo(actionKey));
        }

        [TestCase(true, "Global_lblOnline")]
        [TestCase(false, "Global_lblOffline")]
        public void FriendRow_ServerPresence_UsesLocalizedOnlineOrOffline(bool online, string statusKey)
        {
            var row = new SocialPlayerRow(new SocialPlayer
            {
                IdPlayer = 1,
                Username = "Friend",
                IsOnline = online
            }, null);

            Assert.That(row.PresenceText, Is.EqualTo(LanguageManager.Instance[statusKey]));
        }

        [Test]
        public void DestructiveSocialActions_CancelledConfirmation_DoesNotRunTheAction()
        {
            var window = new MainWindowViewModel();
            const string Username = "TestFriend";
            SocialAction[] actions = { SocialAction.Reject, SocialAction.Cancel, SocialAction.Remove };
            foreach (SocialAction action in actions)
            {
                int confirmations = 0;
                DialogRequest request = SocialActionFeedback.Confirmation(action, Username);
                request.OnAccept = () => confirmations++;

                window.DialogService.ShowDialog(request);

                Assert.That(window.CurrentDialogViewModel.Message, Does.Contain(Username));
                Assert.That(window.CurrentDialogViewModel.CancelCommand.CanExecute(null), Is.True);
                window.CurrentDialogViewModel.CancelCommand.Execute(null);
                Assert.That(window.IsDialogVisible, Is.False);
                Assert.That(confirmations, Is.Zero);
            }
        }

        [TestCase(AccessIssue.SessionRequired, "MessageAuthentication_msgSessionExpired")]
        [TestCase(AccessIssue.RegisteredAccountRequired, "MessageFriends_msgAccountRequired")]
        [TestCase(AccessIssue.PermissionDenied, "MessageFriends_msgPermissionDenied")]
        public void SocialFailure_AccessFault_ExplainsSpecificRestriction(AccessIssue issue, string expected)
        {
            var feedback = SocialActionFeedback.Failure(new FaultException<AccessIssue>(issue));
            Assert.That(feedback.MessageKey, Is.EqualTo(expected));
        }

        [TestCase(SocialOutcome.IncomingRequestPending, "MessageFriends_msgPendingFriendRequest")]
        [TestCase(SocialOutcome.RequestAlreadyPending, "MessageFriends_msgSentFriendRequest")]
        public void SendRequest_PendingPair_IdentifiesWhoSentFirst(SocialOutcome result, string expected)
        {
            Assert.That(SocialActionFeedback.Result(SocialAction.Send, result).MessageKey, Is.EqualTo(expected));
        }

        [Test]
        public void MutationFeedback_TimeoutAndKnownStaleRequest_UsesDistinctMessages()
        {
            DialogRequest uncertain = SocialActionFeedback.Failure(new TimeoutException());
            DialogRequest stale = SocialActionFeedback.Result(
                SocialAction.Accept, SocialOutcome.RequestUnavailable);
            DialogRequest guest = SocialActionFeedback.Failure(
                new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired));

            Assert.That(uncertain.MessageKey, Is.EqualTo("MessageFriends_msgOutcomeUnknown"));
            Assert.That(stale.MessageKey, Is.EqualTo("MessageFriends_msgRequestUnavailable"));
            Assert.That(guest.MessageKey, Is.EqualTo("MessageFriends_msgAccountRequired"));
        }

        [TestCase(RegistrationIssue.VerificationMailRejected)]
        [TestCase(RegistrationIssue.VerificationMailUncertain)]
        public void Recovery_MailFailure_BlocksImmediateResendAndAllowsReturning(RegistrationIssue issue)
        {
            var model = WpfTestHost.Invoke(() =>
            {
                var recovery = new VerifyEmailViewModel("test@example.com", true,
                    (context, password) => throw new FaultException<RegistrationIssue>(issue),
                    (context, code, password) => { }, () => { }, () => { }, (context, code) => { });
                recovery.Initialize(null, new MainWindowViewModel().DialogService, new TestLogger<VerifyEmailViewModel>());
                recovery.ResendCodeCommand.Execute(null);
                return recovery;
            });

            Assert.That(SpinWait.SpinUntil(() => WpfTestHost.Invoke(() =>
                model.CancelCommand.CanExecute(null)), TimeSpan.FromSeconds(5)), Is.True);
            WpfTestHost.Invoke(() =>
            {
                Assert.That(model.ResendCodeCommand.CanExecute(null), Is.False);
                Assert.That(model.RemainingWait, Is.Not.Empty);
                model.CancelCommand.Execute(null);
            });
        }

        [Test]
        public void AccountMutation_ExpiredSession_RequestsLogin()
        {
            var fault = new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            var logger = new TestLogger<VerifyEmailViewModel>();
            Assert.That(AccountFailureDialogs.ForPasswordChange(fault, logger).MessageKey,
                Is.EqualTo("MessageAuthentication_msgSessionExpired"));
            Assert.That(AccountFailureDialogs.ForAccountDeletion(fault, logger).MessageKey,
                Is.EqualTo("MessageAuthentication_msgSessionExpired"));
        }

        [Test]
        public void Recovery_VerifiedCode_ShowsPasswordWithoutSavingIt()
        {
            // Arrange
            string checkedCode = null;
            bool saved = false;
            var model = WpfTestHost.Invoke(() => new VerifyEmailViewModel(
                "test@example.com", true, (context, password) => 120,
                (context, code, password) => saved = true, () => { }, () => { },
                (context, code) => checkedCode = code));
            WpfTestHost.Invoke(() => model.ResendCodeCommand.Execute(null));
            Assert.That(SpinWait.SpinUntil(() => WpfTestHost.Invoke(() =>
                model.CancelCommand.CanExecute(null)), TimeSpan.FromSeconds(5)), Is.True);

            // Act
            WpfTestHost.Invoke(() =>
            {
                for (int index = 0; index < model.Digits.Count; index++)
                {
                    model.Digits[index] = "1";
                }

                model.VerifyCodeCommand.Execute(null);
            });

            // Assert
            Assert.That(SpinWait.SpinUntil(() => WpfTestHost.Invoke(() =>
                model.ShowNewPassword), TimeSpan.FromSeconds(5)), Is.True);
            Assert.That((checkedCode, saved, model.ShowCode), Is.EqualTo(("111111", false, false)));
            WpfTestHost.Invoke(() => model.CancelCommand.Execute(null));
        }

        [Test]
        public void EmailChange_AfterPasswordAccepted_OnlyShowsCode()
        {
            // Arrange
            var model = WpfTestHost.Invoke(() => new VerifyEmailViewModel(
                "test@example.com", false, (context, password) => 120,
                (context, code, password) => { }, () => { }, () => { }));
            Assert.That((model.ShowCurrentPassword, model.ShowCode), Is.EqualTo((true, false)));

            // Act
            WpfTestHost.Invoke(() => model.ResendCodeCommand.Execute(
                new PasswordBox { Password = "test-password" }));

            // Assert
            Assert.That(SpinWait.SpinUntil(() => WpfTestHost.Invoke(() =>
                model.ShowCode), TimeSpan.FromSeconds(5)), Is.True);
            Assert.That((model.ShowCurrentPassword, model.ShowNewPassword), Is.EqualTo((false, false)));
            WpfTestHost.Invoke(() => model.CancelCommand.Execute(null));
        }

        private static void VerifyPageBindings()
        {
            var styles = new ResourceDictionary
            {
                Source = new Uri(
                    "/DominoAllFives.Client.WPF;component/Styles/GlobalStyles.xaml", UriKind.Relative)
            };
            var dictionaries = Application.Current.Resources.MergedDictionaries;
            dictionaries.Add(styles);
            var session = new PlayerSession();
            var navigation = new MatchWorkerNavigation();
            var dialogs = new MainWindowViewModel().DialogService;
            var lifecycle = new SessionLifecycle(session, new SessionClient(), navigation, dialogs);
            try
            {
                var service = new SocialClient();
                var pictures = new ProfilePictureImageService(new TestLogger<ProfilePictureImageService>());
                var friends = new FriendsViewModel(session, navigation, lifecycle, service, dialogs, pictures);
                var friendsPage = new FriendsPage { DataContext = friends };
                PreparePage(friendsPage);
                Assert.That(((ListBox)friendsPage.FindName("lstFriends")).ItemsSource,
                    Is.SameAs(friends.Friends));
                Assert.That(((ListBox)friendsPage.FindName("lstSentRequests")).ItemsSource,
                    Is.SameAs(friends.SentRequests));
                Assert.That(((ListBox)friendsPage.FindName("lstReceivedRequests")).ItemsSource,
                    Is.SameAs(friends.ReceivedRequests));
                Assert.That(((Button)friendsPage.FindName("btnSearch")).Command,
                    Is.SameAs(friends.SearchCommand));

                var profile = new PlayerProfileViewModel(2, session, navigation, service, dialogs, pictures);
                var profilePage = new PublicProfilePage { DataContext = profile };
                PreparePage(profilePage);
                Assert.That(((Button)profilePage.FindName("btnFriendshipAction")).Command,
                    Is.SameAs(profile.FriendshipActionCommand));
            }
            finally
            {
                lifecycle.StopMonitoring();
                dictionaries.Remove(styles);
            }
        }

        private static void PreparePage(Page page)
        {
            var size = new Size(1600, 900);
            page.Measure(size);
            page.Arrange(new Rect(size));
            page.UpdateLayout();
            page.Dispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(() => { }));
        }
    }
}
