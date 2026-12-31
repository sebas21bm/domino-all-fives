using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using DominoAllFives.BusinessLogic.Managers;
using DominoAllFives.BusinessLogic.Storage;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;
using DominoAllFives.DataAccess.Models;
using DominoAllFives.DataAccess.Repositories;
using Player = DominoAllFives.DataAccess.Models.Player;

namespace DominoAllFives.BusinessLogic.Controllers
{
    /// <summary>Applies friendship and request rules over stored player accounts.</summary>
    public sealed class SocialController
    {
        private const int MaximumFriends = 99;
        private const int MaximumOutgoingRequests = 99;
        private const int MaximumSearchResults = 30;

        private readonly ProfilePictureStorage _pictureStorage;

        public SocialController(ProfilePictureStorage pictureStorage)
        {
            _pictureStorage = pictureStorage ?? throw new ArgumentNullException(
                nameof(pictureStorage));
        }

        public static bool IsAvailable(int playerId)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                return context.Player
                    .Where(player => player.IdPlayer == playerId)
                    .Where(player => !player.IsDeleted)
                    .Where(player => !player.IsGuest)
                    .Any(player => !player.IsBanned);
            }
        }

        public static bool IsValidSearch(string username)
        {
            return AccountRules.IsUsernameValid(username?.Trim());
        }

        public static int[] GetFriendIds(int playerId)
        {
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                return new SocialRepository(context).GetActiveFriendIds(playerId);
            }
        }

        public SocialSnapshot GetSocialSnapshot(int playerId)
        {
            SocialRepository.PlayerSummary[] friends;
            SocialRepository.PendingRequestSummary[] requests;
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                SocialRepository repository = new SocialRepository(context);
                friends = repository.GetFriends(playerId);
                requests = repository.GetPendingRequests(playerId);
            }

            List<SocialRequest> sent = new List<SocialRequest>();
            List<SocialRequest> received = new List<SocialRequest>();
            foreach (SocialRepository.PendingRequestSummary request in requests)
            {
                List<SocialRequest> destination = request.IsOutgoing ? sent : received;
                SocialRelationship relationship = request.IsOutgoing
                    ? SocialRelationship.Outgoing
                    : SocialRelationship.Incoming;
                destination.Add(new SocialRequest
                {
                    IdRequest = request.IdRequest,
                    Timestamp = DateTime.SpecifyKind(request.Timestamp, DateTimeKind.Utc),
                    Player = new SocialPlayer
                    {
                        IdPlayer = request.PeerId,
                        Username = request.Username,
                        Picture = _pictureStorage.GetProfileThumbnail(request.PictureFile),
                        RequestId = request.IdRequest,
                        Relationship = relationship
                    }
                });
            }

            return new SocialSnapshot
            {
                Friends = friends.Select(CreateFriend).ToArray(),
                Received = received.ToArray(),
                Sent = sent.ToArray()
            };
        }

        public SocialPlayer[] SearchPlayers(int playerId, string username)
        {
            if (!IsValidSearch(username))
            {
                return Array.Empty<SocialPlayer>();
            }

            SocialRepository.PlayerSummary[] matches;
            FriendRequest[] requests;
            HashSet<int> friendIds;
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                SocialRepository repository = new SocialRepository(context);
                matches = repository.SearchPlayers(playerId, username.Trim(), MaximumSearchResults);
                if (matches.Length == 0)
                {
                    return Array.Empty<SocialPlayer>();
                }

                int[] matchIds = matches.Select(player => player.IdPlayer).ToArray();
                requests = repository.FindPendingRequests(playerId, matchIds);
                friendIds = new HashSet<int>(repository.GetFriendIds(playerId));
            }

            Dictionary<int, FriendRequest> requestsByPlayer = new Dictionary<int, FriendRequest>();
            foreach (FriendRequest request in requests)
            {
                int peerId = request.IdSender == playerId ? request.IdReceiver : request.IdSender;
                if (!requestsByPlayer.ContainsKey(peerId))
                {
                    requestsByPlayer.Add(peerId, request);
                }
            }

            List<SocialPlayer> results = new List<SocialPlayer>(matches.Length);
            foreach (SocialRepository.PlayerSummary player in matches)
            {
                SocialPlayer result = CreateSearchResult(
                    playerId, player, friendIds, requestsByPlayer);
                results.Add(result);
            }

            return results.ToArray();
        }

        /// <summary>
        /// Gets available friends and their current presence for invitation selection.
        /// </summary>
        public SocialPlayer[] GetEligibleFriends(int playerId)
        {
            SocialRepository.PlayerSummary[] friends;
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                SocialRepository repository = new SocialRepository(context);
                friends = repository.GetFriends(playerId);
            }

            List<SocialPlayer> eligible = new List<SocialPlayer>();
            foreach (SocialRepository.PlayerSummary friend in friends)
            {
                if (!friend.IsBanned)
                {
                    eligible.Add(CreateFriend(friend));
                }
            }

            return eligible.ToArray();
        }

        public SocialOutcome SendFriendRequest(int playerId, int receiverId)
        {
            if (playerId == receiverId)
            {
                return SocialOutcome.CannotAddSelf;
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                SocialRepository repository = new SocialRepository(context);
                PlayerPair players = LockPlayers(
                    new PlayerRepository(context), playerId, receiverId);
                SocialOutcome outcome = ValidateSend(repository, players, playerId, receiverId);
                if (outcome != SocialOutcome.Success)
                {
                    return outcome;
                }

                repository.AddRequest(playerId, receiverId);
                context.SaveChanges();
                transaction.Commit();
                return SocialOutcome.Success;
            }
        }

        public SocialOutcome AcceptFriendRequest(int playerId, int requestId, out int peerId)
        {
            return ResolveRequest(playerId, requestId, SocialRepository.Accepted, out peerId);
        }

        public SocialOutcome RejectFriendRequest(int playerId, int requestId, out int peerId)
        {
            return ResolveRequest(playerId, requestId, SocialRepository.Rejected, out peerId);
        }

        public SocialOutcome CancelFriendRequest(int playerId, int requestId, out int peerId)
        {
            return ResolveRequest(playerId, requestId, SocialRepository.Cancelled, out peerId);
        }

        public SocialOutcome RemoveFriend(int playerId, int otherPlayerId)
        {
            if (playerId == otherPlayerId)
            {
                return SocialOutcome.FriendshipUnavailable;
            }

            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                SocialRepository repository = new SocialRepository(context);
                PlayerPair players = LockPlayers(
                    new PlayerRepository(context), playerId, otherPlayerId);
                if (!CanUseSocial(players.Actor))
                {
                    return SocialOutcome.PlayerUnavailable;
                }

                if (!repository.RemoveFriendship(playerId, otherPlayerId))
                {
                    return SocialOutcome.FriendshipUnavailable;
                }

                transaction.Commit();
                return SocialOutcome.Success;
            }
        }

        private static SocialOutcome ValidateSend(
            SocialRepository repository,
            PlayerPair players,
            int senderId,
            int receiverId)
        {
            if (!CanUseSocial(players.Actor) || !CanUseSocial(players.Peer))
            {
                return SocialOutcome.PlayerUnavailable;
            }

            if (repository.AreFriends(senderId, receiverId))
            {
                return SocialOutcome.AlreadyFriends;
            }

            FriendRequest pending = repository.FindPendingRequestBetween(senderId, receiverId);
            if (pending != null)
            {
                return pending.IdSender == senderId
                    ? SocialOutcome.RequestAlreadyPending
                    : SocialOutcome.IncomingRequestPending;
            }

            if (!HasFriendCapacity(repository, senderId, receiverId))
            {
                return SocialOutcome.FriendLimitReached;
            }

            if (repository.CountOutgoingRequests(senderId) >= MaximumOutgoingRequests)
            {
                return SocialOutcome.OutgoingRequestLimitReached;
            }

            return SocialOutcome.Success;
        }

        private static SocialOutcome ResolveRequest(
            int playerId,
            int requestId,
            string resolution,
            out int peerId)
        {
            peerId = 0;
            using (DominoAllFivesEntities context = new DominoAllFivesEntities())
            {
                SocialRepository repository = new SocialRepository(context);
                FriendRequest snapshot = repository.FindRequest(requestId);
                if (!CanResolveRequest(snapshot, playerId, resolution))
                {
                    return SocialOutcome.RequestUnavailable;
                }

                int otherPlayerId = snapshot.IdSender
                    == playerId ? snapshot.IdReceiver : snapshot.IdSender;
                using (DbContextTransaction transaction = context.Database.BeginTransaction())
                {
                    PlayerPair players = LockPlayers(
                        new PlayerRepository(context), playerId, otherPlayerId);
                    FriendRequest request = repository.FindPendingRequestForUpdate(requestId);
                    if (!CanResolveRequest(request, playerId, resolution))
                    {
                        return SocialOutcome.RequestUnavailable;
                    }

                    bool accepting = resolution == SocialRepository.Accepted;
                    if (!CanUseSocial(players.Actor) || (accepting && !CanUseSocial(players.Peer)))
                    {
                        return SocialOutcome.PlayerUnavailable;
                    }

                    if (accepting)
                    {
                        SocialOutcome outcome = AddFriendship(repository, playerId, otherPlayerId);
                        if (outcome != SocialOutcome.Success)
                        {
                            return outcome;
                        }
                    }

                    request.State = resolution;
                    context.SaveChanges();
                    transaction.Commit();
                    peerId = otherPlayerId;
                    return SocialOutcome.Success;
                }
            }
        }

        private static bool CanResolveRequest(
            FriendRequest request, int playerId, string resolution)
        {
            if (request == null || request.State != SocialRepository.Pending)
            {
                return false;
            }

            int owner = resolution == SocialRepository.Cancelled
                ? request.IdSender : request.IdReceiver;
            return playerId == owner;
        }

        private static SocialOutcome AddFriendship(
            SocialRepository repository, int playerId, int peerId)
        {
            if (repository.AreFriends(playerId, peerId))
            {
                return SocialOutcome.AlreadyFriends;
            }

            if (!HasFriendCapacity(repository, playerId, peerId))
            {
                return SocialOutcome.FriendLimitReached;
            }

            repository.AddFriendship(playerId, peerId);
            return SocialOutcome.Success;
        }

        private static bool HasFriendCapacity(SocialRepository repository, int playerId, int peerId)
        {
            return repository.CountFriends(playerId) < MaximumFriends
                && repository.CountFriends(peerId) < MaximumFriends;
        }

        private static PlayerPair LockPlayers(PlayerRepository repository, int playerId, int peerId)
        {
            // Account deletion uses the same row locks as both players' quotas.
            Player first = repository.GetByIdForUpdate(Math.Min(playerId, peerId));
            Player second = repository.GetByIdForUpdate(Math.Max(playerId, peerId));
            if (playerId < peerId)
            {
                return new PlayerPair(first, second);
            }

            return new PlayerPair(second, first);
        }

        private static bool CanUseSocial(Player player)
        {
            return player != null && !player.IsDeleted && !player.IsGuest && !player.IsBanned;
        }

        private SocialPlayer CreateFriend(SocialRepository.PlayerSummary player)
        {
            return new SocialPlayer
            {
                IdPlayer = player.IdPlayer,
                Username = player.Username,
                Picture = _pictureStorage.GetProfileThumbnail(player.PictureFile),
                IsOnline = SessionManager.GetPresence(player.IdPlayer) == PlayerPresence.Online,
                Relationship = SocialRelationship.Friends
            };
        }

        private SocialPlayer CreateSearchResult(
            int playerId,
            SocialRepository.PlayerSummary player,
            HashSet<int> friendIds,
            Dictionary<int, FriendRequest> requestsByPlayer)
        {
            if (friendIds.Contains(player.IdPlayer))
            {
                return CreateFriend(player);
            }

            SocialPlayer result = new SocialPlayer
            {
                IdPlayer = player.IdPlayer,
                Username = player.Username,
                Picture = _pictureStorage.GetProfileThumbnail(player.PictureFile),
                Relationship = SocialRelationship.None
            };

            if (requestsByPlayer.TryGetValue(player.IdPlayer, out FriendRequest request))
            {
                result.RequestId = request.IdFriendRequest;
                result.Relationship = request.IdSender == playerId
                    ? SocialRelationship.Outgoing
                    : SocialRelationship.Incoming;
            }

            return result;
        }

        private sealed class PlayerPair
        {
            public Player Actor { get; }
            public Player Peer { get; }

            public PlayerPair(Player actor, Player peer)
            {
                Actor = actor;
                Peer = peer;
            }
        }
    }
}
