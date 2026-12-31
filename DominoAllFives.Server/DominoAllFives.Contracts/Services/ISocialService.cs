using System.ServiceModel;
using DominoAllFives.Contracts.Domain;
using DominoAllFives.Contracts.Enums;

namespace DominoAllFives.Contracts.Services
{
    /// <summary>Provides authenticated social operations and optional duplex updates.</summary>
    [ServiceContract(Namespace = "urn:domino-all-fives:services",
        CallbackContract = typeof(ISocialCallback), SessionMode = SessionMode.Required)]
    public interface ISocialService
    {
        /// <summary>Subscribes the current duplex channel to the player's social changes.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        void OpenSocialSession(string sessionKey);

        /// <summary>Gets the player's friendships and both lists of pending requests.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        SocialSnapshot GetSocialSnapshot(string sessionKey);

        /// <summary>Finds players by a partial username.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(SocialOutcome))]
        SocialPlayer[] SearchPlayers(string sessionKey, string username);

        /// <summary>Gets the selected player's public profile.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        [FaultContract(typeof(ProfileIssue))]
        PlayerProfile GetPublicProfile(string sessionKey, int playerId);

        /// <summary>Sends a new friendship request from the authenticated player.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        SocialOutcome SendFriendRequest(string sessionKey, int playerId);

        /// <summary>Accepts a pending request directed to the authenticated player.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        SocialOutcome AcceptFriendRequest(string sessionKey, int requestId);

        /// <summary>Rejects a pending request directed to the authenticated player.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        SocialOutcome RejectFriendRequest(string sessionKey, int requestId);

        /// <summary>Cancels a pending request sent by the authenticated player.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        SocialOutcome CancelFriendRequest(string sessionKey, int requestId);

        /// <summary>Removes the authenticated player's relationship with a friend.</summary>
        [OperationContract(IsInitiating = true, IsTerminating = false)]
        [FaultContract(typeof(AccessIssue))]
        SocialOutcome RemoveFriend(string sessionKey, int playerId);
    }
}
