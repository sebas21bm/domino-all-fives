using System.ServiceModel;

namespace DominoAllFivesService
{
    // Keep named App.config endpoints when Visual Studio regenerates Reference.cs.
    public partial class SessionAccountClient
    {
        public SessionAccountClient(string endpointName)
            : base(endpointName)
        {
        }
    }

    public partial class RegistrationServiceClient
    {
        public RegistrationServiceClient(string endpointName)
            : base(endpointName)
        {
        }
    }

    public partial class AccountServiceClient
    {
        public AccountServiceClient(string endpointName)
            : base(endpointName)
        {
        }
    }

    public partial class ProfileServiceClient
    {
        public ProfileServiceClient(string endpointName)
            : base(endpointName)
        {
        }
    }

    public partial class RankingRemoteServiceClient
    {
        public RankingRemoteServiceClient(string endpointName)
            : base(endpointName)
        {
        }
    }

    public partial class MatchHistoryServiceClient
    {
        public MatchHistoryServiceClient(string endpointName)
            : base(endpointName)
        {
        }
    }

    public partial class SocialServiceClientBase
    {
        public SocialServiceClientBase(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }

    public partial class SocialServiceClient
    {
        public SocialServiceClient(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }

    public partial class InvitationServiceClient
    {
        public InvitationServiceClient(string endpointName)
            : base(endpointName)
        {
        }
    }
}

namespace LobbyService
{
    public partial class LobbyServiceClientBase
    {
        public LobbyServiceClientBase(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }

    public partial class LobbyServiceClient
    {
        public LobbyServiceClient(InstanceContext callback,
            System.ServiceModel.Channels.Binding binding, EndpointAddress address)
            : base(callback, binding, address)
        {
        }

        public LobbyServiceClient(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }
}

namespace MatchService
{
    public partial class MatchServiceClientBase
    {
        public MatchServiceClientBase(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }

    public partial class MatchServiceClient
    {
        public MatchServiceClient(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }
}

namespace ChatService
{
    public partial class ChatServiceClientBase
    {
        public ChatServiceClientBase(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }

    public partial class ChatServiceClient
    {
        public ChatServiceClient(InstanceContext callback, string endpointName)
            : base(callback, endpointName)
        {
        }
    }
}