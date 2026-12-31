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
        private const string EndpointName = "RegistrationEndpoint";

        /// <inheritdoc/>
        public PlayerAccount Register(
            AccountRegistration registrationData, Guid verificationContext, string verificationCode)
        {
            PlayerAccount InvokeRegister(RegistrationServiceClient proxy)
            {
                return proxy.Register(registrationData, verificationContext, verificationCode);
            }

            return WcfInvoker.Invoke<RegistrationServiceClient, PlayerAccount>(
                CreateProxy, InvokeRegister);
        }

        /// <inheritdoc/>
        public int SendRegistrationCode(
            AccountRegistration registrationData,
            Guid verificationContext)
        {
            int InvokeSendRegistrationCode(RegistrationServiceClient proxy)
            {
                proxy.InnerChannel.OperationTimeout = WcfOperationTimeouts.emailDelivery;
                return proxy.SendRegistrationCode(registrationData, verificationContext);
            }

            return WcfInvoker.Invoke<RegistrationServiceClient, int>(
                CreateProxy, InvokeSendRegistrationCode);
        }

        private static RegistrationServiceClient CreateProxy()
        {
            return new RegistrationServiceClient(EndpointName);
        }
    }
}
