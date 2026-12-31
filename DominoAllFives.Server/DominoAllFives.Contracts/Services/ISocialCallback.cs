using System.ServiceModel;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>Signals that an authenticated player's social snapshot can be refreshed.</summary>
    public interface ISocialCallback
    {
        /// <summary>
        /// Signals that the client should refresh its social snapshot.
        /// </summary>
        [OperationContract(IsOneWay = true)]
        void OnSocialChanged();
    }
}
