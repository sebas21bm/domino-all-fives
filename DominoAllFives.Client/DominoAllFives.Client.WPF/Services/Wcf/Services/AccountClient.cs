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
            return WcfInvoker.Invoke<AccountServiceClient, int>(
                () => new AccountServiceClient(EndpointName),
                proxy =>
                {
                    proxy.InnerChannel.OperationTimeout = TimeSpan.FromSeconds(25);
                    return proxy.RequestPasswordRecovery(email, verificationContext);
                });
        }

        /// <inheritdoc/>
        public void VerifyRecoveryCode(string email, Guid verificationContext, string code)
        {
            WcfInvoker.Invoke<AccountServiceClient>(
                () => new AccountServiceClient(EndpointName),
                proxy => proxy.VerifyRecoveryCode(email, verificationContext, code));
        }

        /// <inheritdoc/>
        public void RecoverPassword(
            string email,
            Guid verificationContext,
            string code,
            string newPassword)
        {
            WcfInvoker.Invoke<AccountServiceClient>(
                () => new AccountServiceClient(EndpointName),
                proxy => proxy.RecoverPassword(email, verificationContext, code, newPassword));
        }

        /// <inheritdoc/>
        public int SendEmailChangeCode(
            string sessionKey,
            string email,
            string password,
            Guid verificationContext)
        {
            return WcfInvoker.Invoke<AccountServiceClient, int>(
                () => new AccountServiceClient(EndpointName),
                proxy =>
                {
                    proxy.InnerChannel.OperationTimeout = TimeSpan.FromSeconds(25);
                    return proxy.SendEmailChangeCode(sessionKey, email, password, verificationContext);
                });
        }

        /// <inheritdoc/>
        public void ChangeEmail(
            string sessionKey,
            string email,
            string password,
            Guid verificationContext,
            string code)
        {
            WcfInvoker.Invoke<AccountServiceClient>(
                () => new AccountServiceClient(EndpointName),
                proxy => proxy.ChangeEmail(sessionKey, email, password, verificationContext, code));
        }

        /// <inheritdoc/>
        public void ChangePassword(string sessionKey, string currentPassword, string newPassword)
        {
            WcfInvoker.Invoke<AccountServiceClient>(
                () => new AccountServiceClient(EndpointName),
                proxy => proxy.ChangePassword(sessionKey, currentPassword, newPassword));
        }

        /// <inheritdoc/>
        public void DeleteAccount(string sessionKey, string password)
        {
            WcfInvoker.Invoke<AccountServiceClient>(
                () => new AccountServiceClient(EndpointName),
                proxy => proxy.DeleteAccount(sessionKey, password));
        }

        /// <inheritdoc/>
        public void ChangePreferredLanguage(string sessionKey, string preferredLanguageId)
        {
            WcfInvoker.Invoke<AccountServiceClient>(
                () => new AccountServiceClient(EndpointName),
                proxy => proxy.ChangePreferredLanguage(sessionKey, preferredLanguageId));
        }
    }
}
