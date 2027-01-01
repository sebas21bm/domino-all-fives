using System;
using System.Collections.Generic;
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
        [Test]
        public void ValidateSnapshot_NullResponse_RejectsUpdate()
        {
            // Arrange
            SocialSnapshot snapshot = null;

            // Act
            void Validate()
            {
                FriendsViewModel.ValidateSnapshot(snapshot);
            }

            // Assert
            Assert.Throws<InvalidOperationException>(Validate);
        }

        [Test]
        public void ValidateSnapshot_EmptyLists_AcceptsUpdate()
        {
            // Arrange
            SocialSnapshot snapshot = new SocialSnapshot
            {
                Friends = new List<SocialPlayer>(),
                Received = new List<SocialRequest>(),
                Sent = new List<SocialRequest>()
            };

            // Act
            void Validate()
            {
                FriendsViewModel.ValidateSnapshot(snapshot);
            }

            // Assert
            Assert.DoesNotThrow(Validate);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ValidateSnapshot_IncompleteList_RejectsEntireUpdate(bool invalidFriend)
        {
            // Arrange
            SocialSnapshot snapshot = new SocialSnapshot
            {
                Friends = new List<SocialPlayer>(),
                Received = new List<SocialRequest>(),
                Sent = new List<SocialRequest>()
            };
            if (invalidFriend)
            {
                snapshot.Friends.Add(null);
            }
            else
            {
                snapshot.Sent.Add(new SocialRequest());
            }

            // Act
            void Validate()
            {
                FriendsViewModel.ValidateSnapshot(snapshot);
            }

            // Assert
            Assert.Throws<InvalidOperationException>(Validate);
        }

        [TestCase(AccountIssue.Banned, "Recovery_msgBanned")]
        [TestCase(AccountIssue.RecoveryUnavailable, "Recovery_msgUnavailable")]
        [TestCase(AccountIssue.PlayerNotFound, "Recovery_msgUnknownEmail")]
        public void Recovery_AccountRejected_SelectsSpecificMessage(
            AccountIssue issue, string expected)
        {
            Assert.That(VerifyEmailViewModel.RecoveryFailureKey(issue), Is.EqualTo(expected));
        }

        [Test]
        public void ModalLayers_CloseInOrder_OnlyRestoreTheirOwnContent()
        {
            void VerifyModalOnUi()
            {
                // Arrange
                Button page = new Button();
                WPF.Controls.ModalLayer form = new WPF.Controls.ModalLayer
                {
                    ContentBelow = page,
                    Visibility = Visibility.Collapsed
                };
                Grid frame = new Grid
                {
                    Children = { page, form }
                };
                WPF.Controls.ModalLayer alert = new WPF.Controls.ModalLayer
                {
                    ContentBelow = frame,
                    Visibility = Visibility.Collapsed
                };
                Grid root = new Grid
                {
                    Children = { frame, alert }
                };
                System.Windows.Interop.HwndSourceParameters settings =
                    new System.Windows.Interop.HwndSourceParameters("Modal test")
                {
                    WindowStyle = 0
                };
                using (System.Windows.Interop.HwndSource source =
                    new System.Windows.Interop.HwndSource(settings))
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
            }

            WpfTestHost.Invoke(VerifyModalOnUi);
        }

        [TestCase(0, false, false)]
        [TestCase(1048576, true, false)]
        [TestCase(1048577, false, true)]
        [TestCase(3000000, false, true)]
        public void PictureSelection_ChecksLengthBeforeReading(
            int length, bool accepted, bool tooLarge)
        {
            // Arrange
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream(new byte[length]))
            {
                // Act
                ProfilePictureFileResult selection = ProfilePictureFileService.ReadSelection(
                    stream, "photo.png");

                // Assert
                Assert.That(selection.IsSuccessful, Is.EqualTo(accepted));
                Assert.That(selection.TooLarge, Is.EqualTo(tooLarge));
                Assert.That(stream.Position, Is.EqualTo(accepted ? length : 0));
            }
        }

        [Test]
        public void ProfilePicture_MissingAndCorruptData_DisplayUnavailableResource()
        {
            void VerifyPicturesOnUi()
            {
                // Arrange
                ProfilePictureImageService pictures = new ProfilePictureImageService(
                    new TestLogger<ProfilePictureImageService>());

                // Act
                System.Windows.Media.Imaging.BitmapImage missing = pictures.GetProfilePicture(
                    Array.Empty<byte>());
                System.Windows.Media.Imaging.BitmapImage corrupt = pictures.GetProfilePicture(
                    new byte[] { 1, 2, 3 });

                // Assert
                Assert.That(missing, Is.SameAs(ProfilePictureImageService.UnavailablePicture));
                Assert.That(missing.PixelWidth, Is.GreaterThan(0));
                Assert.That(corrupt, Is.SameAs(missing));
                System.Windows.Media.Imaging.BitmapImage defaultPicture =
                    pictures.GetProfilePicture(null);
                Assert.That(defaultPicture, Is.Not.SameAs(missing));
                Assert.That(defaultPicture.PixelWidth, Is.GreaterThan(0));
            }

            WpfTestHost.Invoke(VerifyPicturesOnUi);
        }

        [Test]
        public void CreateGame_AllowedOptions_DisplaysPlayerCountsAndScoreTargets()
        {
            // Arrange
            int[] ReadOptions()
            {
                ResourceDictionary styles = new ResourceDictionary
                {
                    Source = new Uri(
                        "/DominoAllFives.Client.WPF;component/Styles/GlobalStyles.xaml",
                        UriKind.Relative)
                };
                Application.Current.Resources.MergedDictionaries.Add(styles);
                try
                {
                    Page page = new WPF.Views.CreateGame();
                    int ReadValue(string control)
                    {
                        return (int)((RadioButton)page.FindName(control)).Content;
                    }

                    return new[]
                    {
                        ReadValue("rdoPlayers2"), ReadValue("rdoPlayers3"),
                        ReadValue("rdoPlayers4"), ReadValue("rdoPoints100"),
                        ReadValue("rdoPoints150"), ReadValue("rdoPoints200"),
                        ReadValue("rdoPoints250")
                    };
                }
                finally
                {
                    Application.Current.Resources.MergedDictionaries.Remove(styles);
                }
            }

            // Act
            int[] values = WpfTestHost.Invoke(ReadOptions);

            // Assert
            Assert.That(values, Is.EqualTo(new[] { 2, 3, 4, 100, 150, 200, 250 }));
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
            PlayerSession session = new PlayerSession();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            IDialogService dialogs = new MainWindowViewModel().DialogService;
            SessionLifecycle lifecycle = new SessionLifecycle(
                session, new SessionClient(), navigation, dialogs);
            MainMenuViewModel menu = new MainMenuViewModel(session);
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

        [TestCase(SocialRelationship.None,
            "Friends_lblRelationshipNone", "Global_btnSendFriendRequest")]
        [TestCase(SocialRelationship.Friends,
            "Friends_lblRelationshipFriends", "Friends_lblRelationshipFriends")]
        [TestCase(SocialRelationship.Outgoing,
            "Friends_lblRelationshipOutgoing", "Friends_lblRelationshipOutgoing")]
        [TestCase(SocialRelationship.Incoming,
            "Friends_lblRelationshipIncoming", "Global_btnAccept")]
        public void SearchRow_Relationship_UsesTheCorrespondingLabel(
            SocialRelationship relationship, string statusKey, string actionKey)
        {
            SocialPlayerRow row = new SocialPlayerRow(new SocialPlayer
            {
                IdPlayer = 1,
                Username = "Player",
                Relationship = relationship
            }, null);

            Assert.That(row.RelationshipText, Is.EqualTo(LanguageManager.Instance[statusKey]));
            Assert.That(SocialRelationshipLabels.RequestAction(relationship),
                Is.EqualTo(actionKey));
        }

        [TestCase(true, "Global_lblOnline")]
        [TestCase(false, "Global_lblOffline")]
        public void FriendRow_ServerPresence_UsesLocalizedOnlineOrOffline(
            bool online, string statusKey)
        {
            SocialPlayerRow row = new SocialPlayerRow(new SocialPlayer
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
            MainWindowViewModel window = new MainWindowViewModel();
            const string Username = "TestFriend";
            SocialAction[] actions =
            {
                SocialAction.Reject,
                SocialAction.Cancel,
                SocialAction.Remove
            };
            foreach (SocialAction action in actions)
            {
                int confirmations = 0;
                DialogRequest request = SocialActionFeedback.Confirmation(action, Username);

                void CountConfirmation()
                {
                    confirmations++;
                }

                request.OnAccept = CountConfirmation;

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
        public void SocialFailure_AccessFault_ExplainsSpecificRestriction(
            AccessIssue issue, string expected)
        {
            DialogRequest feedback = SocialActionFeedback.Failure(
                new FaultException<AccessIssue>(issue));
            Assert.That(feedback.MessageKey, Is.EqualTo(expected));
        }

        [TestCase(SocialOutcome.IncomingRequestPending, "MessageFriends_msgPendingFriendRequest")]
        [TestCase(SocialOutcome.RequestAlreadyPending, "MessageFriends_msgSentFriendRequest")]
        public void SendRequest_PendingPair_IdentifiesWhoSentFirst(
            SocialOutcome result, string expected)
        {
            Assert.That(SocialActionFeedback.Result(SocialAction.Send, result).MessageKey,
                Is.EqualTo(expected));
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
        public void Recovery_MailFailure_BlocksImmediateResendAndAllowsReturning(
            RegistrationIssue issue)
        {
            VerifyEmailViewModel CreateRecoveryOnUi()
            {
                VerifyEmailViewModel recovery = new VerifyEmailViewModel(
                    "test@example.com",
                    (RejectCode, IgnoreUpdate),
                    (IgnoreNavigation, IgnoreNavigation),
                    IgnoreCode);
                recovery.Initialize(null, new MainWindowViewModel().DialogService,
                    new TestLogger<VerifyEmailViewModel>());
                recovery.ResendCodeCommand.Execute(null);
                return recovery;
            }

            int RejectCode(Guid context, string password)
            {
                throw new FaultException<RegistrationIssue>(issue);
            }

            VerifyEmailViewModel model = WpfTestHost.Invoke(CreateRecoveryOnUi);

            bool IsReadyOnUi()
            {
                return WpfTestHost.Invoke(CanCancel);
            }

            bool CanCancel()
            {
                return model.CancelCommand.CanExecute(null);
            }

            Assert.That(SpinWait.SpinUntil(IsReadyOnUi, TimeSpan.FromSeconds(5)), Is.True);

            void CheckResendOnUi()
            {
                Assert.That(model.ResendCodeCommand.CanExecute(null), Is.False);
                Assert.That(model.RemainingWait, Is.Not.Empty);
                model.CancelCommand.Execute(null);
            }

            WpfTestHost.Invoke(CheckResendOnUi);
        }

        [Test]
        public void AccountMutation_ExpiredSession_RequestsLogin()
        {
            FaultException<AccessIssue> fault = new FaultException<AccessIssue>(
                AccessIssue.SessionRequired);
            TestLogger<VerifyEmailViewModel> logger = new TestLogger<VerifyEmailViewModel>();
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

            VerifyEmailViewModel CreateRecoveryOnUi()
            {
                return new VerifyEmailViewModel(
                    "test@example.com",
                    (SendCode, SavePassword),
                    (IgnoreNavigation, IgnoreNavigation),
                    RecordCode);
            }

            int SendCode(Guid context, string password)
            {
                return 120;
            }

            void SavePassword(Guid context, string code, string password)
            {
                saved = true;
            }

            void RecordCode(Guid context, string code)
            {
                checkedCode = code;
            }

            VerifyEmailViewModel model = WpfTestHost.Invoke(CreateRecoveryOnUi);

            void Resend()
            {
                model.ResendCodeCommand.Execute(null);
            }

            WpfTestHost.Invoke(Resend);

            bool IsReadyOnUi()
            {
                return WpfTestHost.Invoke(CanCancel);
            }

            bool CanCancel()
            {
                return model.CancelCommand.CanExecute(null);
            }

            Assert.That(SpinWait.SpinUntil(IsReadyOnUi, TimeSpan.FromSeconds(5)), Is.True);

            void EnterCode()
            {
                for (int index = 0; index < model.Digits.Count; index++)
                {
                    model.Digits[index] = "1";
                }

                model.VerifyCodeCommand.Execute(null);
            }

            // Act
            WpfTestHost.Invoke(EnterCode);

            bool CanResetOnUi()
            {
                return WpfTestHost.Invoke(IsResetVisible);
            }

            bool IsResetVisible()
            {
                return model.ShowNewPassword;
            }

            // Assert
            Assert.That(SpinWait.SpinUntil(CanResetOnUi, TimeSpan.FromSeconds(5)), Is.True);
            Assert.That((checkedCode, saved, model.ShowCode), Is.EqualTo(("111111", false, false)));

            void Cancel()
            {
                model.CancelCommand.Execute(null);
            }

            WpfTestHost.Invoke(Cancel);
        }

        [Test]
        public void EmailChange_AfterPasswordAccepted_OnlyShowsCode()
        {
            // Arrange

            VerifyEmailViewModel CreateVerificationOnUi()
            {
                return new VerifyEmailViewModel(
                    "test@example.com",
                    (SendCode, IgnoreUpdate),
                    (IgnoreNavigation, IgnoreNavigation));
            }

            int SendCode(Guid context, string password)
            {
                return 120;
            }

            VerifyEmailViewModel model = WpfTestHost.Invoke(CreateVerificationOnUi);
            Assert.That((model.ShowCurrentPassword, model.ShowCode), Is.EqualTo((true, false)));

            void Resend()
            {
                model.ResendCodeCommand.Execute(
                    new PasswordBox
                    {
                        Password = "test-password"
                    });
            }

            // Act
            WpfTestHost.Invoke(Resend);

            bool HasCodeOnUi()
            {
                return WpfTestHost.Invoke(IsCodeVisible);
            }

            bool IsCodeVisible()
            {
                return model.ShowCode;
            }

            // Assert
            Assert.That(SpinWait.SpinUntil(HasCodeOnUi, TimeSpan.FromSeconds(5)), Is.True);
            Assert.That((model.ShowCurrentPassword,
                model.ShowNewPassword), Is.EqualTo((false, false)));

            void Cancel()
            {
                model.CancelCommand.Execute(null);
            }

            WpfTestHost.Invoke(Cancel);
        }

        private static void VerifyPageBindings()
        {
            ResourceDictionary styles = new ResourceDictionary
            {
                Source = new Uri(
                    "/DominoAllFives.Client.WPF;component/Styles/GlobalStyles.xaml",
                        UriKind.Relative)
            };
            System.Collections.ObjectModel.Collection<ResourceDictionary> dictionaries =
                Application.Current.Resources.MergedDictionaries;
            dictionaries.Add(styles);
            PlayerSession session = new PlayerSession();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            IDialogService dialogs = new MainWindowViewModel().DialogService;
            SessionLifecycle lifecycle = new SessionLifecycle(
                session, new SessionClient(), navigation, dialogs);
            try
            {
                SocialClient service = new SocialClient();
                ProfilePictureImageService pictures = new ProfilePictureImageService(
                    new TestLogger<ProfilePictureImageService>());
                FriendsViewModel friends = new FriendsViewModel(
                    session, navigation, lifecycle, service, dialogs, pictures);
                FriendsPage friendsPage = new FriendsPage
                {
                    DataContext = friends
                };
                PreparePage(friendsPage);
                Assert.That(((ListBox)friendsPage.FindName("lstFriends")).ItemsSource,
                    Is.SameAs(friends.Friends));
                Assert.That(((ListBox)friendsPage.FindName("lstSentRequests")).ItemsSource,
                    Is.SameAs(friends.SentRequests));
                Assert.That(((ListBox)friendsPage.FindName("lstReceivedRequests")).ItemsSource,
                    Is.SameAs(friends.ReceivedRequests));
                Assert.That(((Button)friendsPage.FindName("btnSearch")).Command,
                    Is.SameAs(friends.SearchCommand));

                PlayerProfileViewModel profile = new PlayerProfileViewModel(
                    2, session, navigation, service, dialogs, pictures);
                PublicProfilePage profilePage = new PublicProfilePage
                {
                    DataContext = profile
                };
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
            Size size = new Size(1600, 900);
            page.Measure(size);
            page.Arrange(new Rect(size));
            page.UpdateLayout();
            page.Dispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(IgnoreNavigation));
        }

        private static void IgnoreCode(Guid context, string code)
        {

        }

        private static void IgnoreUpdate(Guid context, string code, string password)
        {

        }

        private static void IgnoreNavigation()
        {

        }
    }
}
