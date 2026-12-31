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
            bool RegisterSubscription(int actor)
            {
                OperationContext context = OperationContext.Current;
                ISocialCallback callback = context.GetCallbackChannel<ISocialCallback>();
                if (!SocialSubscriptions.Register(actor, sessionKey, callback, context.Channel))
                {
                    throw new FaultException<AccessIssue>(AccessIssue.SessionRequired);
                }

                return true;
            }

            RunSocial(sessionKey, RegisterSubscription);
        }

        /// <inheritdoc/>
        public SocialSnapshot GetSocialSnapshot(string sessionKey)
        {
            SocialSnapshot LoadSnapshot(int actor)
            {
                return CreateSocialController().GetSocialSnapshot(actor);
            }

            return RunSocial(sessionKey, LoadSnapshot);
        }

        /// <inheritdoc/>
        public SocialPlayer[] SearchPlayers(string sessionKey, string username)
        {
            SocialPlayer[] Search(int actor)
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
            }

            return RunSocial(sessionKey, Search);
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

            PlayerProfile ReadProfile(int actor)
            {
                return ReadPublicProfile(playerId);
            }

            return isGuest
                ? ReadPublicProfile(playerId)
                : RunSocial(sessionKey, ReadProfile);
        }

        /// <inheritdoc/>
        public SocialOutcome SendFriendRequest(string sessionKey, int playerId)
        {
            SocialOutcome SendRequest(int actor)
            {
                SocialOutcome outcome = CreateSocialController().SendFriendRequest(actor, playerId);
                PublishSocialChange(outcome, actor, playerId);
                return outcome;
            }

            return RunSocial(sessionKey, SendRequest);
        }

        /// <inheritdoc/>
        public SocialOutcome AcceptFriendRequest(string sessionKey, int requestId)
        {
            SocialOutcome AcceptRequest(int actor)
            {
                SocialOutcome outcome = CreateSocialController().AcceptFriendRequest(
                    actor, requestId, out int peer);
                PublishSocialChange(outcome, actor, peer);
                return outcome;
            }

            return RunSocial(sessionKey, AcceptRequest);
        }

        /// <inheritdoc/>
        public SocialOutcome RejectFriendRequest(string sessionKey, int requestId)
        {
            SocialOutcome RejectRequest(int actor)
            {
                SocialOutcome outcome = CreateSocialController().RejectFriendRequest(
                    actor, requestId, out int peer);
                PublishSocialChange(outcome, actor, peer);
                return outcome;
            }

            return RunSocial(sessionKey, RejectRequest);
        }

        /// <inheritdoc/>
        public SocialOutcome CancelFriendRequest(string sessionKey, int requestId)
        {
            SocialOutcome CancelRequest(int actor)
            {
                SocialOutcome outcome = CreateSocialController().CancelFriendRequest(
                    actor, requestId, out int peer);
                PublishSocialChange(outcome, actor, peer);
                return outcome;
            }

            return RunSocial(sessionKey, CancelRequest);
        }

        /// <inheritdoc/>
        public SocialOutcome RemoveFriend(string sessionKey, int playerId)
        {
            SocialOutcome DeleteFriendship(int actor)
            {
                SocialOutcome outcome = CreateSocialController().RemoveFriend(actor, playerId);
                PublishSocialChange(outcome, actor, playerId);
                return outcome;
            }

            return RunSocial(sessionKey, DeleteFriendship);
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

        private PlayerProfile ReadPublicProfile(int playerId)
        {
            if (playerId <= 0)
            {
                throw new FaultException<ProfileIssue>(ProfileIssue.PlayerNotFound);
            }

            return GetPlayerProfile(playerId, publicView: true);
        }

        private FaultException CreateSocialPersistenceFault(Exception error)
        {
            return CreatePersistenceFault(
                error, "The social operation could not access persistence.");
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
            catch (SqlException ex)
            {
                throw CreateSocialPersistenceFault(ex);
            }
            catch (EntityException ex)
            {
                throw CreateSocialPersistenceFault(ex);
            }
            catch (DbUpdateException ex)
            {
                throw CreateSocialPersistenceFault(ex);
            }
            catch (DbEntityValidationException ex)
            {
                throw CreateSocialPersistenceFault(ex);
            }
        }
    }
}
