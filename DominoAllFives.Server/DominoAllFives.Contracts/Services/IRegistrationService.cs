using System;
using System.ServiceModel;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>Exposes account creation over WCF.</summary>
    [ServiceContract(Namespace = "urn:domino-all-fives:services")]
    public interface IRegistrationService
    {
        /// <summary>Validates the registration details and sends a code for this attempt.</summary>
        /// <param name = "registrationData">The account information supplied by the player.</param>
        /// <param name = "verificationContext">The identifier of this verification attempt.</param>
        /// <returns>The resend interval in seconds after SMTP acceptance.</returns>
        /// <exception cref = "FaultException{RegistrationIssue}">
        /// The code could not be issued.
        /// </exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationIssue))]
        int SendRegistrationCode(AccountRegistration registrationData, Guid verificationContext);

        /// <summary>Verifies the code, creates an account and opens its server session.</summary>
        /// <param name = "registrationData">The account information supplied by the player.</param>
        /// <param name = "verificationContext">
        /// The identifier used when requesting the code.
        /// </param>
        /// <param name = "verificationCode">The temporary code supplied by the player.</param>
        /// <returns>The created account with its server session key.</returns>
        /// <exception cref = "FaultException{RegistrationIssue}">
        /// The registration was rejected.
        /// </exception>
        /// <exception cref = "FaultException">
        /// The server could not complete registration.
        /// </exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationIssue))]
        PlayerAccount Register(
            AccountRegistration registrationData,
                Guid verificationContext, string verificationCode);
    }
}
