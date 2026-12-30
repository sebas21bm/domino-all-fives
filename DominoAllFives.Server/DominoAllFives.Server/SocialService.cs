using System;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Data.SqlClient;
using System.ServiceModel;
using DominoAllFives.BusinessLogic.Controllers;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.Contracts.Services;
using DominoAllFives.Server.Infrastructure;
using DominoAllFives.Server.Logging;

namespace DominoAllFives.Server
{
    public partial class DominoService : ISocialService
    {
        /// <inheritdoc/>
        public void OpenSocialSession(string sessionKey)
        {
            RunSocial(sessionKey, actor =>
            {
                OperationContext context = OperationContext.Current;
                ISocialCallback callback = context.GetCallbackChannel<ISocialCallback>();
                if (!SocialSubscriptions.Register(actor, sessionKey, callback, context.Channel))
                {
                    throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
                }

                return true;
            });
        }

        /// <inheritdoc/>
        public SocialSnapshot GetSocialSnapshot(string sessionKey)
        {
            return RunSocial(sessionKey, actor => CreateSocialController().GetSocialSnapshot(actor));
        }

        /// <inheritdoc/>
        public SocialPlayer[] SearchPlayers(string sessionKey, string username)
        {
            return RunSocial(sessionKey, actor =>
            {
                if (string.IsNullOrWhiteSpace(username))
                {
                    return Array.Empty<SocialPlayer>();
                }

                if (!SocialController.IsValidSearch(username))
                {
                    throw new FaultException<SocialOutcome>(SocialOutcome.InvalidSearch);
                }

                return CreateSocialController().SearchPlayers(actor, username);
            });
        }

        /// <inheritdoc/>
        public PlayerProfile GetPublicProfile(string sessionKey, int playerId)
        {
            ValidateSessionKey(sessionKey);
            bool isGuest;
            try
            {
                isGuest = SessionManager.IsGuest(sessionKey);
            }
            catch (KeyNotFoundException)
            {
                throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
            }

            return isGuest
                ? ReadPublicProfile(playerId)
                : RunSocial(sessionKey, actor => ReadPublicProfile(playerId));
        }

        /// <inheritdoc/>
        public SocialOutcome SendFriendRequest(string sessionKey, int playerId)
        {
            return RunSocial(sessionKey, actor =>
            {
                SocialOutcome outcome = CreateSocialController().SendFriendRequest(actor, playerId);
                PublishSocialChange(outcome, actor, playerId);
                return outcome;
            });
        }

        /// <inheritdoc/>
        public SocialOutcome AcceptFriendRequest(string sessionKey, int requestId)
        {
            return RunSocial(sessionKey, actor =>
            {
                SocialOutcome outcome = CreateSocialController().AcceptFriendRequest(
                    actor, requestId, out int peer);
                PublishSocialChange(outcome, actor, peer);
                return outcome;
            });
        }

        /// <inheritdoc/>
        public SocialOutcome RejectFriendRequest(string sessionKey, int requestId)
        {
            return RunSocial(sessionKey, actor =>
            {
                SocialOutcome outcome = CreateSocialController().RejectFriendRequest(
                    actor, requestId, out int peer);
                PublishSocialChange(outcome, actor, peer);
                return outcome;
            });
        }

        /// <inheritdoc/>
        public SocialOutcome CancelFriendRequest(string sessionKey, int requestId)
        {
            return RunSocial(sessionKey, actor =>
            {
                SocialOutcome outcome = CreateSocialController().CancelFriendRequest(
                    actor, requestId, out int peer);
                PublishSocialChange(outcome, actor, peer);
                return outcome;
            });
        }

        /// <inheritdoc/>
        public SocialOutcome RemoveFriend(string sessionKey, int playerId)
        {
            return RunSocial(sessionKey, actor =>
            {
                SocialOutcome outcome = CreateSocialController().RemoveFriend(actor, playerId);
                PublishSocialChange(outcome, actor, playerId);
                return outcome;
            });
        }

        private PlayerProfile ReadPublicProfile(int playerId)
        {
            if (playerId <= 0)
            {
                throw new FaultException<ProfileIssue>(ProfileIssue.PlayerNotFound);
            }

            return GetPlayerProfile(playerId);
        }

        private T RunSocial<T>(string sessionKey, Func<int, T> operation)
        {
            try
            {
                int actor = GetSessionPlayerId(sessionKey);
                if (!SocialController.IsAvailable(actor))
                {
                    SessionManager.RemoveSession(sessionKey);
                    throw new FaultException<AccessIssue>(AccessIssue.PermissionDenied);
                }

                return operation(actor);
            }
            catch (Exception ex) when (ex is SqlException
                || ex is EntityException
                || ex is DbUpdateException
                || ex is DbEntityValidationException)
            {
                throw CreatePersistenceFault(ex, "The social operation could not access persistence.");
            }
        }

        private static SocialController CreateSocialController()
        {
            ProfilePictureStorage storage = new ProfilePictureStorage(
                LoggerFactoryProvider.CreateLogger<ProfilePictureStorage>());
            return new SocialController(storage);
        }

        private static void PublishSocialChange(SocialOutcome outcome, int actor, int peer)
        {
            if (outcome == SocialOutcome.Success)
            {
                SocialSubscriptions.Invalidate(actor);
                SocialSubscriptions.Invalidate(peer);
            }
        }
    }
}
