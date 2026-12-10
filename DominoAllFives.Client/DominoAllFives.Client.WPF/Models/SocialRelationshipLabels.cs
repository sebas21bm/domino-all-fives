using DominoAllFivesService;

namespace DominoAllFives.Client.WPF.Models
{
    internal static class SocialRelationshipLabels
    {
        internal static string Status(SocialRelationship relationship)
        {
            switch (relationship)
            {
                case SocialRelationship.Friends:
                    return "Friends_lblRelationshipFriends";
                case SocialRelationship.Outgoing:
                    return "Friends_lblRelationshipOutgoing";
                case SocialRelationship.Incoming:
                    return "Friends_lblRelationshipIncoming";
                default:
                    return "Friends_lblRelationshipNone";
            }
        }

        internal static string RequestAction(SocialRelationship relationship)
        {
            switch (relationship)
            {
                case SocialRelationship.None:
                    return "Global_btnSendFriendRequest";
                case SocialRelationship.Incoming:
                    return "Global_btnAccept";
                default:
                    return Status(relationship);
            }
        }
    }
}
