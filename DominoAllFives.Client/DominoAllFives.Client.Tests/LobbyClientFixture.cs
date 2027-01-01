using System;
using DominoAllFives.Client.WPF.Models;
using DominoAllFives.Client.WPF.Services.Wcf.Services;
using LobbyService;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("DominoAllFives.Client.AdditionalTest")]

namespace DominoAllFives.Client.Tests
{
    internal static class LobbyClientFixture
    {
        internal static LobbyClient Create(
            PlayerSession session, Func<ILobbyServiceCallback, LobbyServiceClient> createProxy)
        {
            return new LobbyClient(session, createProxy);
        }
    }
}
