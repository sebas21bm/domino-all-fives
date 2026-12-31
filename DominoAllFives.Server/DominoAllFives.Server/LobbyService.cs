using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Net.Mail;
using System.ServiceModel;
using System.Threading;

using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Exceptions;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Rules;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Infrastructure.Lobby;
using DominoAllFives.Server.Logging;
using Microsoft.Extensions.Logging;

namespace DominoAllFives.Server
{
    [ServiceBehavior(
        InstanceContextMode = InstanceContextMode.PerSession,
        ConcurrencyMode = ConcurrencyMode.Reentrant,
        IncludeExceptionDetailInFaults = false)]
    public sealed class LobbyService : ILobbyService
    {
        private static readonly TimeSpan checkInterval = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan invitationInterval = TimeSpan.FromSeconds(5);
        private static readonly LobbyController controller;
        private static readonly LobbyCallbackRegistry callbacks;
        private static readonly LobbyEventPublisher publisher;
        private static readonly ILogger<LobbyService> logger;
        private static readonly ProfilePictureStorage pictureStorage;
        private static readonly Timer connectionTimer;
        private static int checkingConnections;

        private readonly HashSet<string> _invitedAddresses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private SessionCallbackRegistration<ILobbyCallback> _registration;
        private string _sessionKey;
        private Player _player;
        private int _invitationLobbyId;
        private DateTime _lastInvitationAttemptUtc;

        static LobbyService()
        {
            LobbyManager lobbyManager = LobbyManager.Instance;
            controller = new LobbyController(lobbyManager);
            callbacks = new LobbyCallbackRegistry();
            SessionManager.SessionEnded += callbacks.RemoveSession;
            publisher = new LobbyEventPublisher(
                callbacks,
                LoggerFactoryProvider.CreateLogger<LobbyEventPublisher>());
            logger = LoggerFactoryProvider.CreateLogger<LobbyService>();
            pictureStorage = new ProfilePictureStorage(
                LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
            SessionManager.SessionEnded += CheckEndedSession;
            connectionTimer = new Timer(CheckWaitingPlayers, null, checkInterval, checkInterval);
        }

        public void OpenLobbySession(string sessionKey)
        {
            Player player = ResolveSessionPlayer(sessionKey);
            OperationContext operationContext = OperationContext.Current;
            ILobbyCallback callback = operationContext.GetCallbackChannel<ILobbyCallback>();
            int playerId = player.PlayerId;
            SessionCallbackRegistration<ILobbyCallback> registration =
                new SessionCallbackRegistration<ILobbyCallback>(callback, sessionKey);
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
                            "The lobby callback channel is unavailable.");
                    }
                }

                ValidateSession(sessionKey);
                _registration = registration;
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

        public void CreateLobby(LobbySettings settings)
        {
            try
            {
                Player player = GetRegisteredPlayer();
                Lobby lobby = controller.CreateLobby(player, settings);
                LobbyManager.Instance.TrackConnection(
                    player.PlayerId,
                    lobby.LobbyId,
                    _sessionKey,
                    DateTime.UtcNow);
                if (!SessionManager.IsActive(_sessionKey))
                {
                    CheckEndedSession(_sessionKey);
                    throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
                }

                publisher.PublishLobbyChanged(lobby);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
        }

        public void JoinLobby(string lobbyCode)
        {
            try
            {
                Player player = GetPlayer();
                Lobby lobby = controller.JoinLobby(player, lobbyCode);

                if (!player.IsGuest)
                {
                    LobbyInvitationManager.Instance.RemoveForReceiverAndLobby(
                        player.PlayerId, lobby.LobbyId);
                }

                LobbyManager.Instance.TrackConnection(
                    player.PlayerId,
                    lobby.LobbyId,
                    _sessionKey,
                    DateTime.UtcNow);
                if (!SessionManager.IsActive(_sessionKey))
                {
                    CheckEndedSession(_sessionKey);
                    throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
                }

                if (player.IsGuest)
                {
                    logger.LogInformation(
                        "Guest {ParticipationId} joined lobby {LobbyId}.",
                        player.PlayerId,
                        lobby.LobbyId);
                }

                publisher.PublishLobbyChanged(lobby);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
        }

        public void SendLobbyInvitation(string recipientEmail)
        {
            int playerId = GetRegisteredPlayer().PlayerId;
            Lobby lobby;
            try
            {
                lobby = controller.GetLobbyForInvitation(playerId);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException)
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            MailAddress recipient = ParseInvitationAddress(recipientEmail);
            if (_invitationLobbyId != lobby.LobbyId)
            {
                _invitationLobbyId = lobby.LobbyId;
                _invitedAddresses.Clear();
            }

            if (_invitedAddresses.Contains(recipient.Address))
            {
                return;
            }

            DateTime nowUtc = DateTime.UtcNow;
            if (nowUtc - _lastInvitationAttemptUtc < invitationInterval)
            {
                throw new FaultException("Please wait before sending another invitation.");
            }

            _lastInvitationAttemptUtc = nowUtc;
            try
            {
                ValidateSession(_sessionKey);
                LobbyInvitationEmail.Send(recipient, lobby.LobbyCode);
                _invitedAddresses.Add(recipient.Address);
            }
            catch (SmtpException ex)
            {
                logger.LogWarning(
                    "Gmail rejected a lobby invitation. SMTP status: {Status}.",
                    ex.StatusCode);
                throw new FaultException("The invitation email could not be sent.");
            }
            catch (FormatException)
            {
                logger.LogWarning("The Gmail sender address is invalid.");
                throw new FaultException("The invitation email could not be sent.");
            }
            catch (InvalidOperationException)
            {
                logger.LogWarning(
                    "The Gmail sender could not be configured for lobby invitations.");
                throw new FaultException("The invitation email could not be sent.");
            }
        }

        public void LeaveLobby()
        {
            try
            {
                Player player = GetPlayer();
                Lobby lobby = controller.LeaveLobby(player.PlayerId);
                if (lobby.State == LobbyState.Closed)
                {
                    PublishLobbyClosed(lobby);
                }
                else
                {
                    publisher.PublishLobbyChanged(lobby);
                }
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
        }

        public void KickPlayer(int lobbyId, int targetPlayerId)
        {
            int hostId = GetRegisteredPlayer().PlayerId;
            if (targetPlayerId == 0)
            {
                throw new FaultException<LobbyIssue>(LobbyIssue.PlayerNotInLobby);
            }

            try
            {
                callbacks.TryGetRegistration(
                    targetPlayerId,
                    out SessionCallbackRegistration<ILobbyCallback> registration);
                Lobby lobby = controller.KickPlayer(
                    hostId,
                    lobbyId,
                    targetPlayerId,
                    out bool banned);

                if (targetPlayerId > 0)
                {
                    LobbyInvitationManager.Instance.RemoveForReceiverAndLobby(
                        targetPlayerId, lobbyId);
                }

                publisher.PublishPlayerExpelled(targetPlayerId, registration, banned);
                publisher.PublishLobbyChanged(lobby);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException)
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }
            catch (SqlException ex)
            {
                throw CreateExpulsionPersistenceFault(ex);
            }
            catch (EntityException ex)
            {
                throw CreateExpulsionPersistenceFault(ex);
            }
            catch (DbUpdateException ex)
            {
                throw CreateExpulsionPersistenceFault(ex);
            }
            catch (TimeoutException ex)
            {
                throw CreateExpulsionPersistenceFault(ex);
            }
        }

        public bool RenewLobby(int lobbyId)
        {
            Player player = GetPlayer();
            (bool retained, Lobby restored) = LobbyManager.Instance.RenewConnection(
                player.PlayerId,
                lobbyId,
                _sessionKey,
                DateTime.UtcNow);
            if (restored != null)
            {
                publisher.PublishLobbyChanged(restored);
            }

            return retained;
        }

        public Lobby GetLobby(string lobbyCode)
        {
            GetPlayer();
            try
            {
                return controller.GetLobby(lobbyCode);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
        }

        public void StartMatch()
        {
            Player player = GetRegisteredPlayer();
            Lobby startingLobby = null;
            bool matchCreated = false;
            MatchHistoryController history = null;
            try
            {
                startingLobby = controller.PrepareLobbyForMatch(player.PlayerId);
                List<int> playerIds = new List<int>();
                foreach (Player participant in startingLobby.Participants)
                {
                    playerIds.Add(participant.PlayerId);
                }

                history = MatchHistoryController.Start(startingLobby, logger);
                MatchService.CreateMatch(
                    startingLobby.LobbyId,
                    playerIds,
                    startingLobby.Settings.TargetPoints,
                    history);
                Lobby lobby = controller.ConfirmMatchStarted(player.PlayerId);
                matchCreated = true;
                ChatService.ClearContext(ChatScope.Lobby, lobby.LobbyId);
                LobbyInvitationManager.Instance.RemoveForLobby(lobby.LobbyId);
                publisher.PublishLobbyChanged(lobby);
                publisher.PublishMatchStarted(lobby, lobby.LobbyId);
            }
            catch (SqlException ex) when (!matchCreated)
            {
                throw CreateMatchStartFault(ex, startingLobby);
            }
            catch (DataException ex) when (!matchCreated)
            {
                throw CreateMatchStartFault(ex, startingLobby);
            }
            catch (TimeoutException ex) when (!matchCreated)
            {
                throw CreateMatchStartFault(ex, startingLobby);
            }
            catch (InvalidOperationException ex) when (!matchCreated)
            {
                throw CreateMatchStartFault(ex, startingLobby);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogDebug(ex, "The player was denied permission to start the match.");
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }
            finally
            {
                if (startingLobby != null && !matchCreated)
                {
                    RestoreFailedStart(player.PlayerId, startingLobby, history);
                }
            }
        }

        public void CloseLobby()
        {
            try
            {
                Player player = GetRegisteredPlayer();
                Lobby lobby = controller.CloseLobby(player.PlayerId);
                PublishLobbyClosed(lobby);
            }
            catch (LobbyRuleException ex)
            {
                throw new FaultException<LobbyIssue>(ex.Issue);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogDebug(ex, "The player was denied permission to close the lobby.");
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }
        }

        private static void RestoreFailedStart(
            int hostId, Lobby startingLobby, MatchHistoryController history)
        {
            if (history != null)
            {
                MatchManager.Instance.RemoveMatch(startingLobby.LobbyId);
                history.Cancel();
            }

            controller.RestoreLobbyAfterMatchStartFailure(hostId);
            foreach (Player participant in startingLobby.Participants)
            {
                if (participant.IsGuest
                    && SessionManager.GetPresence(
                        participant.PlayerId) == PlayerPresence.Offline)
                {
                    ReleaseWaitingGuest(participant.PlayerId);
                }
            }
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
                player = controller.GetAuthenticatedPlayer(sessionKey, pictureStorage);
            }
            catch (KeyNotFoundException ex)
            {
                logger.LogDebug(ex, "The lobby session could not resolve the player.");
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
            catch (SqlException ex)
            {
                logger.LogError(ex, "Lobby session could not resolve player.");
                throw new FaultException("The service could not complete the operation.");
            }
            catch (EntityException ex)
            {
                logger.LogError(ex, "Lobby session could not resolve player.");
                throw new FaultException("The service could not complete the operation.");
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Lobby session could not resolve player.");
                throw new FaultException("The service could not complete the operation.");
            }

            return player;
        }

        private static void CheckWaitingPlayers(object state)
        {
            if (Interlocked.Exchange(ref checkingConnections, 1) != 0)
            {
                return;
            }

            try
            {
                CheckEndedSession(null);
            }
            catch (CommunicationException ex)
            {
                LogConnectionCheckFailure(ex);
            }
            catch (TimeoutException ex)
            {
                LogConnectionCheckFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                LogConnectionCheckFailure(ex);
            }
            finally
            {
                Interlocked.Exchange(ref checkingConnections, 0);
            }
        }

        private static FaultException CreateMatchStartFault(Exception error, Lobby lobby)
        {
            logger.LogError(error, "Match initialization failed for lobby {LobbyId}.",
                lobby?.LobbyId);
            return new FaultException("The service could not start the match.");
        }

        private static void LogConnectionCheckFailure(Exception error)
        {
            logger.LogError(error, "Waiting lobby connection check failed.");
        }

        private static void CheckEndedSession(string sessionKey)
        {
            foreach (Lobby lobby in LobbyManager.Instance.CheckConnections(
                DateTime.UtcNow, sessionKey))
            {
                if (lobby.State == LobbyState.Closed)
                {
                    PublishLobbyClosed(lobby);
                }
                else
                {
                    publisher.PublishLobbyChanged(lobby);
                }
            }
        }

        private static void PublishLobbyClosed(Lobby lobby)
        {
            ChatService.ClearContext(ChatScope.Lobby, lobby.LobbyId);
            LobbyInvitationManager.Instance.RemoveForLobby(lobby.LobbyId);
            publisher.PublishLobbyClosed(lobby);
        }

        private static void ReleaseWaitingGuest(int participationId)
        {
            if (LobbyManager.Instance.TryReleaseWaitingGuest(participationId, out Lobby lobby))
            {
                publisher.PublishLobbyChanged(lobby);
            }
        }

        private static MailAddress ParseInvitationAddress(string recipientEmail)
        {
            string address = recipientEmail?.Trim();
            if (!string.IsNullOrEmpty(address) && address.Length <= ServiceLimits.EmailLength)
            {
                try
                {
                    MailAddress recipient = new MailAddress(address);
                    if (string.Equals(recipient.Address, address, StringComparison.Ordinal))
                    {
                        return recipient;
                    }
                }
                catch (FormatException)
                {
                    throw new FaultException("Enter a valid recipient email address.");
                }
            }

            throw new FaultException("Enter a valid recipient email address.");
        }

        private static FaultException CreateExpulsionPersistenceFault(Exception ex)
        {
            logger.LogError(ex, "The expulsion could not be confirmed.");
            return new FaultException("The service could not complete the operation.");
        }

        private static void ValidateSession(string sessionKey)
        {
            if (!SessionManager.IsActive(sessionKey))
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }
        }

        private Player GetRegisteredPlayer()
        {
            Player player = GetPlayer();
            if (player.IsGuest)
            {
                throw new FaultException<AccessIssue>(AccessIssue.RegisteredAccountRequired);
            }

            return player;
        }

        private Player GetPlayer()
        {
            ValidateSession(_sessionKey);
            if (!callbacks.TryGetRegistration(
                    _player.PlayerId,
                    out SessionCallbackRegistration<ILobbyCallback> current)
                || !ReferenceEquals(current, _registration))
            {
                throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
            }

            return _player;
        }
    }
}