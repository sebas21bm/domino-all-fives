using System.Net.Mail;
using DominoAllFives.BusinessLogic.Email;

namespace DominoAllFives.Server.Infrastructure.Lobby
{
    internal static class LobbyInvitationEmail
    {
        public static void Send(MailAddress recipient, string lobbyCode)
        {
            GmailTransport transport = new GmailTransport();
            transport.Send(recipient, "Domino All Fives", lobbyCode);
        }
    }
}
