
namespace SkillDevelo.Common.Api.GraphApi
{
    namespace Beta
    {
        public class ChannelData
        {
            public string? id { get; set; }  //like 19:{guid}@thread.skype
            public DateTime? createdDateTime { get; set; }
            public string? displayName { get; set; }
            public string? description { get; set; }
            public bool? isFavoriteByDefault { get; set; }
            public string? email { get; set; }
            public string? tenantId { get; set; }
            public string? webUrl { get; set; } //like https://teams.cloud.microsoft/l/channel/{id}/Blbosti...
            public string? filesFolderWebUrl { get; set; } //sharepoint url
            public string? membershipType { get; set; }
            public string? layoutType { get; set; }
            public bool? isArchived { get; set; }
            public ModerationSettingsData? moderationSettings { get; set; }
        }

        public class ModerationSettingsData
        {
            public string? userNewMessageRestriction { get; set; } //": "everyone",
            public string? replyRestriction { get; set; } //": "everyone",
            public bool? allowNewMessageFromBots { get; set; }
            public bool? allowNewMessageFromConnectors { get; set; }
        }

        public class MemberData
        {
            public string? id { get; set; }
            public string? displayName { get; set; }
            public string? userIdentityType { get; set; }
            public string? tenantId { get; set; }
        }

    }
}
