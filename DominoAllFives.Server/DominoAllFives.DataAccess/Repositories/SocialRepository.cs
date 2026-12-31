using System;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Linq.Expressions;
using DominoAllFives.DataAccess.Models;

namespace DominoAllFives.DataAccess.Repositories
{
    /// <summary>Queries the persisted friendships and pending requests of a player.</summary>
    public sealed class SocialRepository
    {
        public const string Pending = "Pending";
        public const string Accepted = "Accepted";
        public const string Rejected = "Rejected";
        public const string Cancelled = "Cancelled";

        private static readonly Expression<Func<Player, PlayerSummary>> projectPlayer = player =>
            new PlayerSummary
            {
                IdPlayer = player.IdPlayer,
                Username = player.Username,
                PictureFile = player.ProfilePicture,
                IsBanned = player.IsBanned
            };

        private readonly DominoAllFivesEntities _context;

        public SocialRepository(DominoAllFivesEntities context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public PlayerSummary[] SearchPlayers(int playerId, string username, int limit)
        {
            // SQL applies the same Username collation as registration and sign-in.
            return _context.Player.AsNoTracking()
                .Where(player => player.IdPlayer != playerId
                    && !player.IsDeleted && !player.IsGuest && player.Username.Contains(username))
                .OrderByDescending(player => player.Username == username)
                .ThenBy(player => player.Username)
                .ThenBy(player => player.IdPlayer)
                .Take(limit)
                .Select(projectPlayer)
                .ToArray();
        }

        public PlayerSummary[] GetFriends(int playerId)
        {
            IQueryable<int> friendIds = FindFriendIds(playerId);
            return _context.Player.AsNoTracking()
                .Where(player => friendIds.Contains(player.IdPlayer)
                    && !player.IsDeleted && !player.IsGuest)
                .OrderBy(player => player.Username)
                .ThenBy(player => player.IdPlayer)
                .Select(projectPlayer)
                .ToArray();
        }

        public int[] GetFriendIds(int playerId)
        {
            return FindFriendIds(playerId).ToArray();
        }

        public int[] GetActiveFriendIds(int playerId)
        {
            IQueryable<int> friendIds = FindFriendIds(playerId);
            return _context.Player.AsNoTracking()
                .Where(player => friendIds.Contains(player.IdPlayer)
                    && !player.IsDeleted && !player.IsGuest && !player.IsBanned)
                .Select(player => player.IdPlayer)
                .ToArray();
        }

        public int CountFriends(int playerId)
        {
            return FindFriendIds(playerId).Count();
        }

        public bool AreFriends(int playerId, int otherPlayerId)
        {
            return FindFriendIds(playerId).Contains(otherPlayerId);
        }

        public PendingRequestSummary[] GetPendingRequests(int playerId)
        {
            IQueryable<PendingRequestSummary> requests = from request in FindPendingRequests(
                playerId)
                           let isOutgoing = request.IdSender == playerId
                           where (isOutgoing
                               && !request.Player.IsDeleted && !request.Player.IsGuest)
                               || (!isOutgoing
                               && !request.Player1.IsDeleted && !request.Player1.IsGuest)
                           orderby request.Timestamp, request.IdFriendRequest
                           select new PendingRequestSummary
                           {
                               IdRequest = request.IdFriendRequest,
                               Timestamp = request.Timestamp,
                               IsOutgoing = isOutgoing,
                               PeerId = isOutgoing ? request.IdReceiver : request.IdSender,
                               Username =
                                   isOutgoing ? request.Player.Username : request.Player1.Username,
                        PictureFile = isOutgoing
                            ? request.Player.ProfilePicture : request.Player1.ProfilePicture
                           };
            return requests.ToArray();
        }

        public FriendRequest[] FindPendingRequests(int playerId, int[] otherPlayerIds)
        {
            return FindPendingRequests(playerId).AsNoTracking()
                .Where(request => (request.IdSender == playerId
                        && otherPlayerIds.Contains(request.IdReceiver))
                    || (request.IdReceiver == playerId
                    && otherPlayerIds.Contains(request.IdSender)))
                .OrderBy(request => request.Timestamp)
                .ThenBy(request => request.IdFriendRequest)
                .ToArray();
        }

        public int[] GetPendingPeerIds(int playerId)
        {
            return FindPendingRequests(playerId)
                .Select(
                    request => request.IdSender == playerId ? request.IdReceiver : request.IdSender)
                .Distinct()
                .ToArray();
        }

        public FriendRequest FindPendingRequestBetween(int playerId, int otherPlayerId)
        {
            return FindPendingRequests(playerId).AsNoTracking()
                .Where(request => request.IdSender == otherPlayerId
                    || request.IdReceiver == otherPlayerId)
                .OrderBy(request => request.Timestamp)
                .ThenBy(request => request.IdFriendRequest)
                .FirstOrDefault();
        }

        public FriendRequest FindRequest(int requestId)
        {
            return _context.FriendRequest.AsNoTracking()
                .SingleOrDefault(request => request.IdFriendRequest == requestId);
        }

        public FriendRequest FindPendingRequestForUpdate(int requestId)
        {
            return _context.FriendRequest
                .Where(request => request.State == Pending)
                .SingleOrDefault(request => request.IdFriendRequest == requestId);
        }

        public int CountOutgoingRequests(int playerId)
        {
            return _context.FriendRequest
                .Where(request => request.State == Pending)
                .Count(request => request.IdSender == playerId);
        }

        public void AddRequest(int senderId, int receiverId)
        {
            _context.FriendRequest.Add(new FriendRequest
            {
                IdSender = senderId,
                IdReceiver = receiverId,
                State = Pending,
                Timestamp = DateTime.UtcNow
            });
        }

        public void AddFriendship(int playerId, int otherPlayerId)
        {
            const string insert =
                "INSERT dbo.Friendship (IdPlayer1, IdPlayer2) VALUES (@low, @high)";
            _context.Database.ExecuteSqlCommand(insert,
                new SqlParameter("@low", Math.Min(playerId, otherPlayerId)),
                new SqlParameter("@high", Math.Max(playerId, otherPlayerId)));
        }

        public bool RemoveFriendship(int playerId, int otherPlayerId)
        {
            const string delete = "DELETE FROM dbo.Friendship "
                + "WHERE (IdPlayer1 = @first AND IdPlayer2 = @second) "
                + "OR (IdPlayer1 = @second AND IdPlayer2 = @first)";
            return _context.Database.ExecuteSqlCommand(delete,
                new SqlParameter("@first", playerId),
                    new SqlParameter("@second", otherPlayerId)) > 0;
        }

        public void RemoveAllFriendships(int playerId)
        {
            const string delete =
                "DELETE FROM dbo.Friendship WHERE IdPlayer1 = @id OR IdPlayer2 = @id";
            _context.Database.ExecuteSqlCommand(delete, new SqlParameter("@id", playerId));
        }

        public void CancelAllPendingRequests(int playerId)
        {
            foreach (FriendRequest request in FindPendingRequests(playerId))
            {
                request.State = Cancelled;
            }
        }

        private IQueryable<int> FindFriendIds(int playerId)
        {
            IQueryable<Player> player = _context.Player.Where(row => row.IdPlayer == playerId);
            IQueryable<int> first = player.SelectMany(
                row => row.Player1).Select(friend => friend.IdPlayer);
            IQueryable<int> second = player.SelectMany(
                row => row.Player2).Select(friend => friend.IdPlayer);
            return first.Union(second);
        }

        private IQueryable<FriendRequest> FindPendingRequests(int playerId)
        {
            return _context.FriendRequest
                .Where(request => request.State == Pending)
                .Where(request => request.IdSender == playerId || request.IdReceiver == playerId);
        }

        public sealed class PlayerSummary
        {
            public int IdPlayer { get; set; }
            public string Username { get; set; }
            public string PictureFile { get; set; }
            public bool IsBanned { get; set; }
        }

        public sealed class PendingRequestSummary
        {
            public int IdRequest { get; set; }
            public DateTime Timestamp { get; set; }
            public bool IsOutgoing { get; set; }
            public int PeerId { get; set; }
            public string PictureFile { get; set; }
            public string Username { get; set; }
        }
    }
}
