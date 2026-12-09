using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.GraphApi.Json
{

    // json objects, not complete

    // if context is entity, properties are in object itself, not in @value

    public class MailData
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("createdDateTime")] public DateTime CreatedDateTime { get; set; }
        [JsonPropertyName("lastModifiedDateTime")] public DateTime LastModifiedDateTime { get; set; }
        [JsonPropertyName("receivedDateTime")] public DateTime ReceivedDateTime { get; set; }
        [JsonPropertyName("sentDateTime")] public DateTime SentDateTime { get; set; }
        [JsonPropertyName("hasAttachments")] public bool HasAttachments { get; set; }
        [JsonPropertyName("internetMessageId")] public string InternetMessageId { get; set; }
        [JsonPropertyName("subject")] public string Subject { get; set; }
        [JsonPropertyName("bodyPreview")] public string BodyPreview { get; set; }
        [JsonPropertyName("importance")] public string Importance { get; set; } //"normal",
        [JsonPropertyName("parentFolderId")] public string ParentFolderId { get; set; }
        [JsonPropertyName("isRead")] public bool IsRead { get; set; }
        [JsonPropertyName("isDraft")] public bool IsDraft { get; set; }
        [JsonPropertyName("body")] public MailBody Body { get; set; }
        [JsonPropertyName("sender")] public MailParticipant Sender { get; set; }
        [JsonPropertyName("from")] public MailParticipant From { get; set; }
        [JsonPropertyName("toRecipients")] public MailParticipant[] ToRecipients { get; set; }
        [JsonPropertyName("ccRecipients")] public MailParticipant[] CcRecipients { get; set; }
        [JsonPropertyName("bccRecipients")] public MailParticipant[] BccRecipients { get; set; }
        [JsonPropertyName("replyTo")] public MailParticipant[] ReplyTo { get; set; }
    }
    public class MailParticipant
    {
        [JsonPropertyName("emailAddress")] public MailAddress EmailAddress { get; set; }
    }
    public class MailAddress
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("address")] public string Address { get; set; } //"petr.novotny@firma.cz"
    }
    public class MailBody
    {
        [JsonPropertyName("contentType")] public string ContentType { get; set; }//html,text?
        [JsonPropertyName("content")] public string Content { get; set; }
    }
    public class UserData
    {
        public string[]? businessPhones { get; set; }
        public string? displayName { get; set; }
        public string? givenName { get; set; }
        public string? jobTitle { get; set; }
        public string? mail { get; set; }
        public string? mobilePhone { get; set; }
        public string? officeLocation { get; set; }
        public string? preferredLanguage { get; set; }
        public string? surname { get; set; }
        public string? userPrincipalName { get; set; }
        public string? id { get; set; }
    }


    public class GroupData
    {
        public string? id { get; set; }
        public DateTime? deletedDateTime { get; set; }
        public string? classification { get; set; }
        public DateTime? createdDateTime { get; set; }
        public object[]? creationOptions { get; set; }
        public string? description { get; set; }
        public string? displayName { get; set; }
        public string? expirationDateTime { get; set; }
        public string[]? groupTypes { get; set; }
        public object[]? infoCatalogs { get; set; }
        public string? isAssignableToRole { get; set; }
        public string? mail { get; set; }
        public bool? mailEnabled { get; set; }
        public string? mailNickname { get; set; }
        public string? membershipRule { get; set; }
        public string? membershipRuleProcessingState { get; set; }
        public string? onPremisesDomainName { get; set; }
        public DateTime? onPremisesLastSyncDateTime { get; set; }
        public string? onPremisesNetBiosName { get; set; }
        public string? onPremisesSamAccountName { get; set; }
        public string? onPremisesSecurityIdentifier { get; set; }
        public bool? onPremisesSyncEnabled { get; set; }
        public string? preferredDataLocation { get; set; }
        public string? preferredLanguage { get; set; }
        public string[]? proxyAddresses { get; set; }
        public DateTime? renewedDateTime { get; set; }
        public object[]? resourceBehaviorOptions { get; set; }
        public object[]? resourceProvisioningOptions { get; set; }
        public bool? securityEnabled { get; set; }
        public string? securityIdentifier { get; set; }
        public string? theme { get; set; }
        public string? uniqueName { get; set; }
        public string? visibility { get; set; }
        public object[]? onPremisesProvisioningErrors { get; set; }
        public object[]? serviceProvisioningErrors { get; set; }
    }

    public class TeamData
    {
        public string? id { get; set; }
        public DateTime? createdDateTime { get; set; }
        public string? displayName { get; set; }
        public string? description { get; set; }
        public string? internalId { get; set; }
        public string? classification { get; set; }
        public string? specialization { get; set; }
        public string? visibility { get; set; }
        public string? webUrl { get; set; }
        public bool? isArchived { get; set; }
        public string? tenantId { get; set; }
        public bool? isMembershipLimitedToOwners { get; set; }
        public string? memberSettings { get; set; } //": null,
        public string? guestSettings { get; set; } //": null,
        public string? messagingSettings { get; set; } //": null,
        public string? funSettings { get; set; } //": null,
        public string? discoverySettings { get; set; } //": null,
        public string? tagSettings { get; set; } //": null,
        public string? summary { get; set; } //": null
    }


    public class MessageData
    {
        public string? id { get; set; }
        public string? replyToId { get; set; }
        public string? etag { get; set; }
        public string? messageType { get; set; }
        public DateTime? createdDateTime { get; set; }
        public DateTime? lastModifiedDateTime { get; set; }
        public DateTime? lastEditedDateTime { get; set; }
        public DateTime? deletedDateTime { get; set; }
        public string? subject { get; set; }
        public string? summary { get; set; }
        public string? chatId { get; set; }
        public string? importance { get; set; }
        public string? locale { get; set; }
        public string? webUrl { get; set; }

        public ParticipantData? from { get; set; }
        public object? onBehalfOf { get; set; }
        public object? policyViolation { get; set; }

        public BodyData? body { get; set; }

        public ChannelIdentityData? channelIdentity { get; set; }

        public AttachmentData[]? attachments { get; set; }
        public MentionData[]? mentions { get; set; }
        public ReactionData[]? reactions { get; set; }

        // eventDetail can be polymorphic; model common fields found in sample responses
        [JsonPropertyName("eventDetail")]
        public EventDetailData? EventDetail { get; set; }
    }

    public class BodyData
    {
        public string? contentType { get; set; }
        public string? content { get; set; }
    }

    public class ChannelIdentityData
    {
        public string? teamId { get; set; }
        public string? channelId { get; set; }
    }

    public class TeamworkUserIdentity 
    {
        [JsonPropertyName("@odata.type")]
        public string? ODataType { get; set; }

        public string? id { get; set; }
        public string? displayName { get; set; }
        public string? userIdentityType { get; set; }
        public string? tenantId { get; set; }
    }

    public class AttachmentData
    {
        public string? id { get; set; }
        public string? contentType { get; set; }
        public string? contentUrl { get; set; }
        public object? content { get; set; }
        public string? name { get; set; }
        public string? thumbnailUrl { get; set; }
        public string? teamsAppId { get; set; }
    }

    public class MentionData
    {
        public object? id { get; set; } //number, not string?
        public string? mentionText { get; set; }
        public object? mentioned { get; set; }
    }

    public class ReactionData
    {
        public string? userId { get; set; }
        public string? reactionType { get; set; }
    }

    public class EventDetailData
    {
        [JsonPropertyName("@odata.type")]
        public string? ODataType { get; set; }

        // Call started fields
        public string? callId { get; set; }
        public string? callEventType { get; set; }

        public CallParticipantData[]? callParticipants { get; set; }

        // Conversation/member role update
        public string[]? conversationMemberRoles { get; set; }
        public ConversationMemberUserData? conversationMemberUser { get; set; }

        // Channel added / Channel details
        public string? channelId { get; set; }
        public string? channelDisplayName { get; set; }

        // Team joining disabled
        public string? teamId { get; set; }

        // Members added event
        public DateTime? visibleHistoryStartDateTime { get; set; }
        public MemberData[]? members { get; set; }

        // Common initiator
        public ParticipantData? initiator { get; set; }
    }

    public class MemberData
    {
        public string? id { get; set; }
        public string? displayName { get; set; }
        public string? userIdentityType { get; set; }
        public string? tenantId { get; set; }
    }


    public class ParticipantData
    {
        public object? application { get; set; }
        public object? device { get; set; }
        public TeamworkUserIdentity? user { get; set; }
    }
    public class CallParticipantData
    {
        public ParticipantData participant { get; set; }
    }

    public class ConversationMemberUserData
    {
        public string? id { get; set; }
        public string? displayName { get; set; }
        public string? userIdentityType { get; set; }
        public string? tenantId { get; set; }
    }


    public class ChatData
    {
        public string? id { get; set; }
        public string? topic { get; set; }
        public DateTime? createdDateTime { get; set; }
        public DateTime? lastUpdatedDateTime { get; set; }
        public string? chatType { get; set; }
        public string? webUrl { get; set; }
        public string? tenantId { get; set; }
        public bool? isHiddenForAllMembers { get; set; }
        public object? viewpoint { get; set; }

        public OnlineMeetingInfoData? onlineMeetingInfo { get; set; }
    }

    public class OnlineMeetingInfoData
    {
        public string? calendarEventId { get; set; }
        public string? joinWebUrl { get; set; }
        public OrganizerData? organizer { get; set; }
    }

    public class OrganizerData
    {
        public string? id { get; set; }
        public string? displayName { get; set; }
        public string? userIdentityType { get; set; }
    }

}
