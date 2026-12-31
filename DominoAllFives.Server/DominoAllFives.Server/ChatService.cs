using System;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.ServiceModel;

using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Infrastructure.Chat;
using DominoAllFives.Server.Logging;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Server
{
    /// <summary>
    /// Coordinates authenticated chat operations and broadcasts messages to context participants.
    /// </summary>
    [ServiceBehavior(
        InstanceContextMode = InstanceContextMode.PerSession,
        ConcurrencyMode = ConcurrencyMode.Reentrant,
        IncludeExceptionDetailInFaults = false)]
    public sealed class ChatService : IChatService
    {
        private static readonly ChatController controller;
        private static readonly ChatCallbackRegistry callbacks;
        private static readonly ChatEventPublisher publisher;
        private static readonly ILogger<ChatService> logger;

        private string _sessionKey;
        private Player _player;

        static ChatService()
        {
            controller = new ChatController(LobbyManager.Instance, MatchManager.Instance);
            callbacks = new ChatCallbackRegistry();
            SessionManager.SessionEnded += callbacks.RemoveSession;
            publisher = new ChatEventPublisher(
                callbacks,
                LoggerFactoryProvider.CreateLogger<ChatEventPublisher>());
            logger = LoggerFactoryProvider.CreateLogger<ChatService>();
        }

        /// <inheritdoc/>
        public void OpenChatSession(string sessionKey)
        {
            Player player = ResolveSessionPlayer(sessionKey);
            IChatCallback callback = OperationContext.Current.GetCallbackChannel<IChatCallback>();
            int playerId = player.PlayerId;
            SessionCallbackRegistration<IChatCallback> registration =
                new SessionCallbackRegistration<IChatCallback>(callback, sessionKey);
            bool callbackRegistered = callbacks.RegisterCallback(playerId, registration);
            if (!callbackRegistered)
            {
                ValidateSession(sessionKey);
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            ICommunicationObject channel = callback as ICommunicationObject;
            bool opened = false;
            try
            {
                if (channel != null)
                {
                    channel.Closed += OnCallbackEnded;
                    channel.Faulted += OnCallbackEnded;
                    if (channel.State == CommunicationState.Closed
                        || channel.State == CommunicationState.Faulted)
                    {
                        throw new CommunicationException(
                            "The chat callback channel is unavailable.");
                    }
                }

                ValidateSession(sessionKey);
                _player = player;
                _sessionKey = sessionKey;
                opened = true;
            }
            finally
            {
                if (!opened)
                {
                    OnCallbackEnded(channel, EventArgs.Empty);
                }
            }

            void OnCallbackEnded(object sender, EventArgs eventArgs)
            {
                callbacks.RemoveCallback(playerId, registration);
                if (channel != null)
                {
                    channel.Closed -= OnCallbackEnded;
                    channel.Faulted -= OnCallbackEnded;
                }
            }
        }

        /// <inheritdoc/>
        public void SendMessage(ChatMessage message)
        {
            ValidateSession(_sessionKey);
            try
            {
                List<int> recipientIds = controller.SendMessage(_player, message);
                publisher.PublishMessageReceived(recipientIds, message);
            }
            catch (ChatRuleException ex)
            {
                logger.LogDebug(
                    ex,
                    "Chat message was rejected with issue {ChatIssue} for player {PlayerId}.",
                    ex.Issue,
                    _player.PlayerId);
                throw new FaultException<ChatIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogDebug(
                    ex,
                    "Chat message was denied for guest player {PlayerId}.",
                    _player.PlayerId);
                throw new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired);
            }
            catch (ArgumentException ex)
            {
                logger.LogError(
                    ex,
                    "Chat message request had an invalid argument for player {PlayerId}.",
                    _player.PlayerId);
                throw new FaultException("The service could not complete the operation.");
            }
        }

        /// <inheritdoc/>
        public List<ChatMessage> GetMissedMessages(
            ChatScope scope,
            int contextId,
            int lastSequenceNumber)
        {
            ValidateSession(_sessionKey);
            try
            {
                return controller.GetMissedMessages(
                    _player,
                    scope,
                    contextId,
                    lastSequenceNumber);
            }
            catch (ChatRuleException ex)
            {
                logger.LogDebug(
                    ex,
                    "Chat history request was rejected with issue {ChatIssue} for player {PlayerId}.",
                    ex.Issue,
                    _player.PlayerId);
                throw new FaultException<ChatIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogDebug(
                    ex,
                    "Chat history request was denied for guest player {PlayerId}.",
                    _player.PlayerId);
                throw new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired);
            }
            catch (ArgumentException ex)
            {
                logger.LogError(
                    ex,
                    "Chat history request had an invalid argument for player {PlayerId}.",
                    _player.PlayerId);
                throw new FaultException("The service could not complete the operation.");
            }
        }

        internal static void ClearContext(ChatScope scope, int contextId)
        {
            controller.ClearContext(scope, contextId);
        }

        private Player ResolveSessionPlayer(string sessionKey)
        {
            if (_sessionKey != null)
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }

            Player player;
            try
            {
                player = controller.GetAuthenticatedPlayer(sessionKey);
            }
            catch (KeyNotFoundException ex)
            {
                logger.LogDebug(ex, "The chat session could not resolve the player.");
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
            catch (SqlException ex)
            {
                logger.LogError(ex, "Chat session could not resolve player.");
                throw new FaultException("The service could not complete the operation.");
            }
            catch (EntityException ex)
            {
                logger.LogError(ex, "Chat session could not resolve player.");
                throw new FaultException("The service could not complete the operation.");
            }

            if (player.IsGuest)
            {
                throw new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired);
            }

            return player;
        }

        private static void ValidateSession(string sessionKey)
        {
            if (!SessionManager.IsActive(sessionKey))
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
        }
    }
}