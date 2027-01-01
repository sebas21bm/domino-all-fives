using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using DominoAllFives.Client.WPF.Localization;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services;
using DominoAllFives.Client.WPF.Services.ProfilePicture;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFives.Client.WPF.ViewModels;
using DominoAllFivesService;
using NUnit.Framework;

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
            // Arrange
            Func<AccountIssue, string> selectMessage = VerifyEmailViewModel.RecoveryFailureKey;

            // Act
            string actual = selectMessage(issue);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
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
                Assert.That(new object[]
                {
                    selection.IsSuccessful, selection.TooLarge, stream.Position
                }, Is.EqualTo(new object[]
                {
                    accepted, tooLarge, accepted ? length : 0
                }));
            }
        }

        [Test]
        public void FriendsCommand_GuestAndRegisteredSession_RequiresRegisteredSession()
        {
            // Arrange
            PlayerSession session = new PlayerSession();
            MatchWorkerNavigation navigation = new MatchWorkerNavigation();
            IDialogService dialogs = new MainWindowViewModel().DialogService;
            SessionLifecycle lifecycle = new SessionLifecycle(
                session, new SessionClient(), navigation, dialogs);
            MainMenuViewModel menu = new MainMenuViewModel(session);
            menu.Initialize(navigation, lifecycle);

            try
            {

                // Act
                session.StartGuest(Guid.NewGuid(), "Guest", "guest-session", -1);
                bool guestCanReadRules = menu.ShowHowToPlayCommand.CanExecute(null);
                bool guestCanViewFriends = menu.GoToFriendsCommand.CanExecute(null);

                session.Start(1, "Player", null, "registered-session");

                // Assert
                Assert.That((guestCanReadRules, guestCanViewFriends, menu.GoToFriendsCommand.CanExecute(null)),
                    Is.EqualTo((true, false, true)));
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
            // Arrange
            SocialPlayer player = new SocialPlayer
            {
                IdPlayer = 1,
                Username = "Player",
                Relationship = relationship
            };

            // Act
            SocialPlayerRow row = new SocialPlayerRow(player, null);

            // Assert
            Assert.That(new object[]
            {
                row.RelationshipText, SocialRelationshipLabels.RequestAction(relationship)
            }, Is.EqualTo(new object[]
            {
                LanguageManager.Instance[statusKey], actionKey
            }));
        }

        [TestCase(true, "Global_lblOnline")]
        [TestCase(false, "Global_lblOffline")]
        public void FriendRow_ServerPresence_UsesLocalizedOnlineOrOffline(
            bool online, string statusKey)
        {
            // Arrange
            SocialPlayer player = new SocialPlayer
            {
                IdPlayer = 1,
                Username = "Friend",
                IsOnline = online
            };

            // Act
            SocialPlayerRow row = new SocialPlayerRow(player, null);

            // Assert
            Assert.That(row.PresenceText, Is.EqualTo(LanguageManager.Instance[statusKey]));
        }

        [Test]
        public void DestructiveSocialActions_CancelledConfirmation_DoesNotRunTheAction()
        {
            // Arrange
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

                // Act
                window.DialogService.ShowDialog(request);

                bool identifiesFriend = window.CurrentDialogViewModel.Message.Contains(Username);
                bool canCancel = window.CurrentDialogViewModel.CancelCommand.CanExecute(null);
                window.CurrentDialogViewModel.CancelCommand.Execute(null);

                // Assert
                Assert.That(new object[]
                {
                    identifiesFriend, canCancel, window.IsDialogVisible, confirmations
                }, Is.EqualTo(new object[]
                {
                    true, true, false, 0
                }));
            }
        }

        [TestCase(AccessIssue.SessionRequired, "MessageAuthentication_msgSessionExpired")]
        [TestCase(AccessIssue.RegisteredAccountRequired, "MessageFriends_msgAccountRequired")]
        [TestCase(AccessIssue.PermissionDenied, "MessageFriends_msgPermissionDenied")]
        public void SocialFailure_AccessFault_ExplainsSpecificRestriction(
            AccessIssue issue, string expected)
        {
            // Arrange
            FaultException<AccessIssue> fault = new FaultException<AccessIssue>(issue);

            // Act
            DialogRequest feedback = SocialActionFeedback.Failure(fault);

            // Assert
            Assert.That(feedback.MessageKey, Is.EqualTo(expected));
        }

        [TestCase(SocialOutcome.IncomingRequestPending, "MessageFriends_msgPendingFriendRequest")]
        [TestCase(SocialOutcome.RequestAlreadyPending, "MessageFriends_msgSentFriendRequest")]
        public void SendRequest_PendingPair_IdentifiesWhoSentFirst(
            SocialOutcome result, string expected)
        {
            // Arrange
            const SocialAction Action = SocialAction.Send;

            // Act
            string actual = SocialActionFeedback.Result(Action, result).MessageKey;

            // Assert
            Assert.That(actual,
                Is.EqualTo(expected));
        }

        [Test]
        public void MutationFeedback_TimeoutAndKnownStaleRequest_UsesDistinctMessages()
        {
            // Arrange
            TimeoutException timeout = new TimeoutException();

            // Act
            DialogRequest uncertain = SocialActionFeedback.Failure(timeout);
            DialogRequest stale = SocialActionFeedback.Result(
                SocialAction.Accept, SocialOutcome.RequestUnavailable);
            DialogRequest guest = SocialActionFeedback.Failure(
                new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired));

            // Assert
            Assert.That(new object[]
            {
                uncertain.MessageKey, stale.MessageKey, guest.MessageKey
            }, Is.EqualTo(new object[]
            {
                "MessageFriends_msgOutcomeUnknown", "MessageFriends_msgRequestUnavailable",
                "MessageFriends_msgAccountRequired"
            }));
        }

        [TestCase(RegistrationIssue.VerificationMailRejected)]
        [TestCase(RegistrationIssue.VerificationMailUncertain)]
        public void Recovery_MailFailure_BlocksImmediateResendAndAllowsReturning(
            RegistrationIssue issue)
        {
            // Arrange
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

            // Act
            VerifyEmailViewModel model = WpfTestHost.Invoke(CreateRecoveryOnUi);

            bool IsReadyOnUi()
            {
                return WpfTestHost.Invoke(CanCancel);
            }

            bool CanCancel()
            {
                return model.CancelCommand.CanExecute(null);
            }

            if (!SpinWait.SpinUntil(IsReadyOnUi, TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("Timed out waiting for IsReadyOnUi.");
            }

            (bool, bool) ReadResendState()
            {
                bool canResend = model.ResendCodeCommand.CanExecute(null);
                bool showsWait = !string.IsNullOrEmpty(model.RemainingWait);
                model.CancelCommand.Execute(null);
                return (canResend, showsWait);
            }

            (bool, bool) state = WpfTestHost.Invoke(ReadResendState);

            // Assert
            Assert.That(state, Is.EqualTo((false, true)));
        }

        [Test]
        public void AccountMutation_ExpiredSession_RequestsLogin()
        {
            // Arrange
            FaultException<AccessIssue> fault = new FaultException<AccessIssue>(
                AccessIssue.SessionRequired);
            TestLogger<VerifyEmailViewModel> logger = new TestLogger<VerifyEmailViewModel>();

            // Act
            string passwordKey = AccountFailureDialogs.ForPasswordChange(fault, logger).MessageKey;
            string deletionKey = AccountFailureDialogs.ForAccountDeletion(fault, logger).MessageKey;

            // Assert
            Assert.That(new object[]
            {
                passwordKey,
                deletionKey
            }, Is.EqualTo(new object[]
            {
                "MessageAuthentication_msgSessionExpired", "MessageAuthentication_msgSessionExpired"
            }));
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

            if (!SpinWait.SpinUntil(IsReadyOnUi, TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("Timed out waiting for IsReadyOnUi.");
            }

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

            if (!SpinWait.SpinUntil(CanResetOnUi, TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("Timed out waiting for CanResetOnUi.");
            }

            // Assert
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
            (bool, bool) initialFields = (model.ShowCurrentPassword, model.ShowCode);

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

            if (!SpinWait.SpinUntil(HasCodeOnUi, TimeSpan.FromSeconds(5)))
            {
                throw new TimeoutException("Timed out waiting for HasCodeOnUi.");
            }

            // Assert
            Assert.That(new object[]
            {
                initialFields, (model.ShowCurrentPassword, model.ShowNewPassword)
            }, Is.EqualTo(new object[]
            {
                (true, false), (false, false)
            }));

            void Cancel()
            {
                model.CancelCommand.Execute(null);
            }

            WpfTestHost.Invoke(Cancel);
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
