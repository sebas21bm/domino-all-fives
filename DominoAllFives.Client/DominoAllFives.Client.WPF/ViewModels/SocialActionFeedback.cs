using System;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.ViewModels
{
    internal static class SocialActionFeedback
    {
        internal static DialogRequest Confirmation(SocialAction action, string username)
        {
            string prefix;
            switch (action)
            {
                case SocialAction.Reject:
                    prefix = "MessageFriends_msgConfirmRejection";
                    break;
                case SocialAction.Cancel:
                    prefix = "MessageFriends_msgDeleteFriendRequest";
                    break;
                case SocialAction.Remove:
                    prefix = "MessageFriends_msgDeleteFriend";
                    break;
                default:
                    return null;
            }

            DialogRequest request = Feedback(DialogType.Confirmation, prefix);
            request.MessageArguments = new object[] { username };
            return request;
        }

        internal static DialogRequest Result(SocialAction action, SocialOutcome outcome)
        {
            switch (outcome)
            {
                case SocialOutcome.Success:
                    return Success(action);
                case SocialOutcome.PlayerUnavailable:
                    return ProfileFailureDialogs.ProfileNotFound();
                default:
                    return ForRelationshipOutcome(outcome);
            }
        }

        private static DialogRequest ForRelationshipOutcome(SocialOutcome outcome)
        {
            switch (outcome)
            {
                case SocialOutcome.CannotAddSelf:
                    return Feedback(DialogType.Warning, "MessageFriends_msgOwnRequest");
                case SocialOutcome.AlreadyFriends:
                    return Feedback(DialogType.Warning, "MessageFriends_msgExistingFriendship");
                case SocialOutcome.RequestAlreadyPending:
                    return Feedback(DialogType.Warning, "MessageFriends_msgSentFriendRequest");
                case SocialOutcome.IncomingRequestPending:
                    return Feedback(DialogType.Warning, "MessageFriends_msgPendingFriendRequest");
                case SocialOutcome.FriendLimitReached:
                    return Feedback(DialogType.Warning, "MessageFriends_msgEitherFriendLimit");
                case SocialOutcome.OutgoingRequestLimitReached:
                    return Feedback(DialogType.Warning, "MessageFriends_msgOutgoingLimit");
                case SocialOutcome.RequestUnavailable:
                    return Feedback(DialogType.Information, "MessageFriends_msgRequestUnavailable");
                case SocialOutcome.FriendshipUnavailable:
                    return Feedback(
                        DialogType.Information, "MessageFriends_msgFriendshipUnavailable");
                default:
                    return FailureDialogs.ForTechnicalFailure(false);
            }
        }

        internal static string AccessMessage(AccessIssue issue)
        {
            switch (issue)
            {
                case AccessIssue.SessionRequired: return "MessageAuthentication_msgSessionExpired";
                case AccessIssue
                    .RegisteredAccountRequired: return "MessageFriends_msgAccountRequired";
                default: return "MessageFriends_msgPermissionDenied";
            }
        }

        internal static DialogRequest Failure(Exception error)
        {
            if (error is FaultException<AccessIssue> access)
            {
                return FailureDialogs.Create(
                    DialogType.Warning, "Global_msgDefaultErrorTitle",
                    AccessMessage(access.Detail));
            }

            return FailureDialogs.Create(
                DialogType.Warning, "Global_msgDefaultErrorTitle",
                    "MessageFriends_msgOutcomeUnknown");
        }

        private static DialogRequest Success(SocialAction action)
        {
            switch (action)
            {
                case SocialAction.Send:
                    return Feedback(DialogType.Success, "MessageFriends_msgRequestSent");
                case SocialAction.Accept:
                    return Feedback(DialogType.Success, "MessageFriends_msgFriendAdded");
                case SocialAction.Reject:
                    return Feedback(DialogType.Success, "MessageFriends_msgRequestRejected");
                default:
                    return null;
            }
        }

        private static DialogRequest Feedback(DialogType type, string messageKey)
        {
            return FailureDialogs.Create(type, messageKey + "Title", messageKey);
        }
    }
}
