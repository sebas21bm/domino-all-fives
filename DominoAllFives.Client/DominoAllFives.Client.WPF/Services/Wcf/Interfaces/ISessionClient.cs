using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Services.Wcf.Interfaces
{
    public interface ISessionClient
    {
        PlayerAccount LoginWithAccount(Credentials credentials);
        GuestSession LoginAsGuest();
        void RenewSession(string sessionKey);
        void Logout(string sessionKey);
    }
}
