using DominoAllFives.Client.WPF.Models;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.ViewModels
{
    internal static class RegistrationFailureDialogs
    {
        internal static bool RequiresAccountEdit(RegistrationIssue issue)
        {
            switch (issue)
            {
                case RegistrationIssue.InvalidRegistrationData:
                case RegistrationIssue.InvalidUsername:
                case RegistrationIssue.InvalidEmail:
                case RegistrationIssue.InvalidPassword:
                case RegistrationIssue.UsernameAlreadyExists:
                case RegistrationIssue.EmailAlreadyExists:
                    return true;
                default:
                    return false;
            }
        }

        internal static DialogRequest ForIssue(RegistrationIssue issue)
        {
            switch (issue)
            {
                case RegistrationIssue.InvalidRegistrationData:
                    return Warning("MessageAccount_msgInvalidData");
                case RegistrationIssue.InvalidUsername:
                    return Warning("MessageAccount_msgInvalidUsername");
                case RegistrationIssue.InvalidEmail:
                    return Warning("MessageAccount_msgInvalidEmail");
                case RegistrationIssue.InvalidPassword:
                    return Warning("MessageAccount_msgUnsafePassword");
                case RegistrationIssue.UsernameAlreadyExists:
                    return Warning("MessageAccount_msgUsernameUsed");
                case RegistrationIssue.EmailAlreadyExists:
                    return Warning("MessageAccount_msgEmailUsed");
                default:
                    return ForVerificationIssue(issue);
            }
        }

        private static DialogRequest ForVerificationIssue(RegistrationIssue issue)
        {
            switch (issue)
            {
                case RegistrationIssue.VerificationIncorrect:
                    return Warning("MessageVerification_msgInvalidCode");
                case RegistrationIssue.VerificationExpired:
                    return Warning("MessageVerification_msgExpiredCode");
                case RegistrationIssue.VerificationAttemptsExhausted:
                    return Warning("MessageVerification_msgAttemptsExceeded");
                case RegistrationIssue.VerificationWait:
                    return Warning("MessageVerification_msgResendWait");
                case RegistrationIssue.VerificationMailUncertain:
                    return Warning("MessageVerification_msgMailUncertain");
                case RegistrationIssue.VerificationMailRejected:
                    return FailureDialogs.Create(DialogType.Error,
                        "MessageVerification_msgEmailServiceErrorTitle",
                        "MessageVerification_msgMailRejected");
                case RegistrationIssue.VerificationMailUnavailable:
                    return FailureDialogs.Create(DialogType.Error,
                        "MessageVerification_msgEmailServiceErrorTitle",
                        "MessageVerification_msgMailUnavailable");
                case RegistrationIssue.VerificationRequired:
                case RegistrationIssue.VerificationUnavailable:
                    return Warning("MessageVerification_msgVerificationRequired");
                default:
                    return FailureDialogs.ForTechnicalFailure(false);
            }
        }

        private static DialogRequest Warning(string messageKey)
        {
            return FailureDialogs.Create(DialogType.Warning, messageKey + "Title", messageKey);
        }
    }
}
