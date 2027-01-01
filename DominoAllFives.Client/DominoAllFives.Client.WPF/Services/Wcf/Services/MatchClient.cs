using System;
using System.ServiceModel;
using DominoAllFives.Client.WPF.Services.Wcf.Callbacks;
using DominoAllFives.Client.WPF.Services.Wcf.Interfaces;
using MatchService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Services
{
    public sealed class MatchClient : IMatchClient
    {
        private const string EndpointName = "MatchEndpoint";

        private volatile DuplexChannel<MatchServiceClient> _connection;
        private volatile bool _disposed;

        public event Action<MatchView> MatchChanged;
        public event Action<PlayerHand> HandChanged;
        public event Action ConnectionLost;

        public MatchView Open(string sessionKey, int matchId)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(MatchClient));
            }

            ResetConnection();
            MatchView result = null;

            void StartSession(MatchServiceClient proxy)
            {
                result = proxy.OpenMatchSession(sessionKey, matchId);
            }

            DuplexChannel<MatchServiceClient> connection = CreateConnection();
            _connection = connection;
            if (_disposed)
            {
                ResetConnection();
                throw new ObjectDisposedException(nameof(MatchClient));
            }

            bool opened = false;
            try
            {
                connection.Open(StartSession);
                opened = true;
            }
            finally
            {
                if (!opened && ReferenceEquals(_connection, connection))
                {
                    _connection = null;
                }
            }

            return result;
        }

        public MatchView GetMatch(int matchId)
        {
            return GetOpenService().GetMatch(matchId);
        }

        public PlayerHand GetHand(int matchId)
        {
            return GetOpenService().GetHand(matchId);
        }

        public void Play(int matchId, DominoTile tile, BoardEnd end, long version)
        {
            GetOpenService().PlayTile(matchId, tile, end, version);
        }

        public void Draw(int matchId, long version)
        {
            GetOpenService().DrawTiles(matchId, version);
        }

        public void Pass(int matchId, long version)
        {
            GetOpenService().PassTurn(matchId, version);
        }

        public void Leave(int matchId)
        {
            GetOpenService().LeaveMatch(matchId);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            ResetConnection();
        }

        private DuplexChannel<MatchServiceClient> CreateConnection()
        {
            DuplexChannel<MatchServiceClient> connection = null;

            void ReceiveMatch(MatchView match)
            {
                if (connection.IsActive && ReferenceEquals(_connection, connection))
                {
                    MatchChanged?.Invoke(match);
                }
            }

            void ReceiveHand(PlayerHand hand)
            {
                if (connection.IsActive && ReferenceEquals(_connection, connection))
                {
                    HandChanged?.Invoke(hand);
                }
            }

            void NotifyDisconnect()
            {
                if (!_disposed && ReferenceEquals(_connection, connection))
                {
                    ConnectionLost?.Invoke();
                }
            }

            MatchCallbackHandler callback = new MatchCallbackHandler(ReceiveMatch, ReceiveHand);
            MatchServiceClient service = new MatchServiceClient(
                new InstanceContext(callback), EndpointName);
            connection = new DuplexChannel<MatchServiceClient>(service, NotifyDisconnect);
            return connection;
        }

        private MatchServiceClient GetOpenService()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(MatchClient));
            }

            DuplexChannel<MatchServiceClient> connection = _connection;
            if (connection == null)
            {
                throw new InvalidOperationException("No active match session.");
            }

            if (!connection.IsActive)
            {
                throw new CommunicationException("No active match session.");
            }

            return connection.Proxy;
        }

        private void ResetConnection()
        {
            DuplexChannel<MatchServiceClient> connection = _connection;
            _connection = null;
            connection?.Release();
        }
    }
}
