using System.Collections.Generic;
using System.ServiceModel;

using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>
    /// Defines authenticated duplex operations for sending and recovering chat messages.
    /// </summary>
    [ServiceContract(
        Namespace = "urn:domino-all-fives:services",
        CallbackContract = typeof(IChatCallback),
        SessionMode = SessionMode.Required)]
    public interface IChatService
    {
        /// <summary>
        /// Associates the duplex chat connection and callback with an authenticated player session.
        /// </summary>
        /// <param name="sessionKey">The authentication token for the player session.</param>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player lacks permission.
        /// </exception>
        /// <exception cref="FaultException">
        /// The server cannot resolve the player session because persistence failed.
        /// </exception>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        void OpenChatSession(string sessionKey);

        /// <summary>
        /// Broadcasts a chat message to the authorized participants of its context.
        /// </summary>
        /// <param name="message">
        /// The message containing the target context and text content.
        /// </param>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player is a guest account.
        /// </exception>
        /// <exception cref="FaultException{ChatIssue}">
        /// The message violates a chat validation rule or the player is not in the target chat.
        /// </exception>
        /// <exception cref="FaultException">
        /// The message request contains invalid arguments.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(ChatIssue))]
        void SendMessage(ChatMessage message);

        /// <summary>
        /// Retrieves buffered messages sent after the specified sequence number for a chat context.
        /// </summary>
        /// <param name="scope">The chat scope (lobby or match).</param>
        /// <param name="contextId">The identifier of the active lobby or match.</param>
        /// <param name="lastSequenceNumber">
        /// The last sequence number already received by the client, or zero to retrieve all buffered messages.
        /// </param>
        /// <returns>
        /// The buffered messages with a sequence number greater than <paramref name="lastSequenceNumber"/>.
        /// </returns>
        /// <exception cref="FaultException{AccessIssue}">
        /// The connection has no authenticated session or the player is a guest account.
        /// </exception>
        /// <exception cref="FaultException{ChatIssue}">
        /// The player does not belong to the target chat context.
        /// </exception>
        /// <exception cref="FaultException">
        /// One or more arguments are out of range.
        /// </exception>
        [OperationContract(IsInitiating = false, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(ChatIssue))]
        List<ChatMessage> GetMissedMessages(
            ChatScope scope,
            int contextId,
            int lastSequenceNumber);
    }
}