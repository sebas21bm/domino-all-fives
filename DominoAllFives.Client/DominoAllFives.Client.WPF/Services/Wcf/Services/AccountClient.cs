using System;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>Invokes account operations through the configured WCF endpoint.</summary>
    public sealed class AccountClient : IAccountClient
    {
        private const string EndpointName = "AccountSettingsEndpoint";

        /// <inheritdoc/>
        public int RequestPasswordRecovery(string email, Guid verificationContext)
        {
            int InvokeRequestPasswordRecovery(AccountServiceClient proxy)
            {
                proxy.InnerChannel.OperationTimeout = WcfOperationTimeouts.emailDelivery;
                return proxy.RequestPasswordRecovery(email, verificationContext);
            }

            return WcfInvoker.Invoke<AccountServiceClient, int>(
                CreateProxy, InvokeRequestPasswordRecovery);
        }

        /// <inheritdoc/>
        public void VerifyRecoveryCode(string email, Guid verificationContext, string code)
        {
            void InvokeVerifyRecoveryCode(AccountServiceClient proxy)
            {
                proxy.VerifyRecoveryCode(email, verificationContext, code);
            }

            WcfInvoker.Invoke<AccountServiceClient>(
                CreateProxy, InvokeVerifyRecoveryCode);
        }

        /// <inheritdoc/>
        public void RecoverPassword(
            string email,
            Guid verificationContext,
            string code,
            string newPassword)
        {
            void InvokeRecoverPassword(AccountServiceClient proxy)
            {
                proxy.RecoverPassword(email, verificationContext, code, newPassword);
            }

            WcfInvoker.Invoke<AccountServiceClient>(
                CreateProxy, InvokeRecoverPassword);
        }

        /// <inheritdoc/>
        public int SendEmailChangeCode(
            string sessionKey,
            string email,
            string password,
            Guid verificationContext)
        {
            int InvokeSendEmailChangeCode(AccountServiceClient proxy)
            {
                proxy.InnerChannel.OperationTimeout = WcfOperationTimeouts.emailDelivery;
                return proxy.SendEmailChangeCode(sessionKey, email, password, verificationContext);
            }

            return WcfInvoker.Invoke<AccountServiceClient, int>(
                CreateProxy, InvokeSendEmailChangeCode);
        }

        /// <inheritdoc/>
        public void ChangeEmail(
            string sessionKey,
            string email,
            string password,
            Guid verificationContext,
            string code)
        {
            void InvokeChangeEmail(AccountServiceClient proxy)
            {
                proxy.ChangeEmail(sessionKey, email, password, verificationContext, code);
            }

            WcfInvoker.Invoke<AccountServiceClient>(
                CreateProxy, InvokeChangeEmail);
        }

        /// <inheritdoc/>
        public void ChangePassword(string sessionKey, string currentPassword, string newPassword)
        {
            void InvokeChangePassword(AccountServiceClient proxy)
            {
                proxy.ChangePassword(sessionKey, currentPassword, newPassword);
            }

            WcfInvoker.Invoke<AccountServiceClient>(
                CreateProxy, InvokeChangePassword);
        }

        /// <inheritdoc/>
        public void DeleteAccount(string sessionKey, string password)
        {
            void InvokeDeleteAccount(AccountServiceClient proxy)
            {
                proxy.DeleteAccount(sessionKey, password);
            }

            WcfInvoker.Invoke<AccountServiceClient>(
                CreateProxy, InvokeDeleteAccount);
        }

        /// <inheritdoc/>
        public void ChangePreferredLanguage(string sessionKey, string preferredLanguageId)
        {
            void InvokeChangePreferredLanguage(AccountServiceClient proxy)
            {
                proxy.ChangePreferredLanguage(sessionKey, preferredLanguageId);
            }

            WcfInvoker.Invoke<AccountServiceClient>(
                CreateProxy, InvokeChangePreferredLanguage);
        }

        private static AccountServiceClient CreateProxy()
        {
            return new AccountServiceClient(EndpointName);
        }
    }
}
