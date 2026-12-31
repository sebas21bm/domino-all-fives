using System;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    /// <summary>
    /// Invokes registration through the generated request/response proxy.
    /// </summary>
    public sealed class RegistrationClient : IRegistrationClient
    {
        /// <inheritdoc/>
        public PlayerAccount Register(
            AccountRegistration registrationData, Guid verificationContext, string verificationCode)
        {
            return WcfInvoker.Invoke<RegistrationServiceClient, PlayerAccount>(
                () => new RegistrationServiceClient(
                "RegistrationEndpoint"),
                proxy => proxy.Register(registrationData, verificationContext, verificationCode));
        }

        /// <inheritdoc/>
        public int SendRegistrationCode(
            AccountRegistration registrationData,
            Guid verificationContext)
        {
            return WcfInvoker.Invoke<RegistrationServiceClient, int>(
                () => new RegistrationServiceClient("RegistrationEndpoint"),
                proxy =>
                {
                    proxy.InnerChannel.OperationTimeout = TimeSpan.FromSeconds(25);
                    return proxy.SendRegistrationCode(registrationData, verificationContext);
                });
        }
    }
}
