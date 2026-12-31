using System.Collections.Generic;

using DominoAllFives.Client.WPF.Services.Wcf.Services;
using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Interfaces
{
    internal interface IPlayerProfileClient
    {
        PlayerProfile GetPublicProfile(string sessionKey, int playerId);
        List<SocialPlayer> SearchPlayers(string sessionKey, string username);
        SocialOutcome Apply(string sessionKey, SocialAction action, int id);
    }
}