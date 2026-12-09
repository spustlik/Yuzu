using SkillDevelo.Common.Api.GraphApi.OData;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.GraphApi.Subscriptions
{

    //warning: do not malform to Subscription in Azure, this is like "Notification"
    public class SubscriptionResource
    {
        public readonly static SubscriptionResource AiInteraction_User = new SubscriptionResource("copilot/users/{userId}/interactionHistory/getAllEnterpriseInteractions", "AiEnterpriseInteraction.Read.All", "AiEnterpriseInteraction.Read.User");
        public readonly static SubscriptionResource AiInteraction = new SubscriptionResource("copilot/interactionHistory/getAllEnterpriseInteractions", "AiEnterpriseInteraction.Read.All");
        public readonly static SubscriptionResource CallRecord = new SubscriptionResource("communications/callRecords", "CallRecords.Read.All");
        public readonly static SubscriptionResource CallRecording = new SubscriptionResource("communications/onlineMeetings/getAllRecordings", "OnlineMeetingRecording.Read.All");
        public readonly static SubscriptionResource CallRecording_Meeting = new SubscriptionResource("communications/onlineMeetings/{onlineMeetingId}/recordings", "OnlineMeetingRecording.Read.All");
        public readonly static SubscriptionResource CallRecording_User = new SubscriptionResource("users/{userId}/onlineMeetings/getAllRecordings", "OnlineMeetingRecording.Read.All");
        public readonly static SubscriptionResource CallTranscript = new SubscriptionResource("communications/onlineMeetings/getAllTranscripts", "OnlineMeetingTranscript.Read.All");
        public readonly static SubscriptionResource CallTranscript_Meeting = new SubscriptionResource("communications/onlineMeetings/{onlineMeetingId}/transcripts", "OnlineMeetingTranscript.Read.All");
        public readonly static SubscriptionResource CallTranscript_User = new SubscriptionResource("users/{userId}/onlineMeetings/getAllTranscripts", "OnlineMeetingTranscript.Read.All");
        public readonly static SubscriptionResource Channel = new SubscriptionResource("teams/getAllChannels", "Channel.ReadBasic.All", "ChannelSettings.Read.All");
        public readonly static SubscriptionResource Channel_Team = new SubscriptionResource("teams/{id}/channels", "Channel.ReadBasic.All", "ChannelSettings.Read.All");
        public readonly static SubscriptionResource Chat = new SubscriptionResource("chats", "Chat.ReadBasic.All", "Chat.Read.All", "Chat.ReadWrite.All");
        public readonly static SubscriptionResource Chat_Id = new SubscriptionResource("chats/{id}", "ChatSettings.Read.Chat*", "ChatSettings.ReadWrite.Chat*", "Chat.Manage.Chat*", "Chat.ReadBasic.All", "Chat.Read.All", "Chat.ReadWrite.All");
        public readonly static SubscriptionResource Chat_App = new SubscriptionResource("appCatalogs/teamsApps/{id}/installedToChats", "Chat.ReadBasic.WhereInstalled", "Chat.Read.WhereInstalled", "Chat.ReadWrite.WhereInstalled");
        public readonly static SubscriptionResource Chat_User = new SubscriptionResource("users/{id}/chats", "Chat.ReadBasic.All", "Chat.Read.All", "Chat.ReadWrite.All");
        public readonly static SubscriptionResource ChatMessage_Team_Channel = new SubscriptionResource("teams/{id}/channels/{id}/messages", "ChannelMessage.Read.Group*", "ChannelMessage.Read.All");
        public readonly static SubscriptionResource ChatMessage_AllTeams = new SubscriptionResource("teams/getAllMessages", "ChannelMessage.Read.All");
        public readonly static SubscriptionResource ChatMessage_Chat = new SubscriptionResource("chats/{id}/messages", "Chat.Read.All");
        public readonly static SubscriptionResource ChatMessage_AllChats = new SubscriptionResource("chats/getAllMessages", "Chat.Read.All");
        public readonly static SubscriptionResource ChatMessage_User = new SubscriptionResource("users/{id}/chats/getAllMessages", "Chat.Read.All", "Chat.ReadWrite.All");
        public readonly static SubscriptionResource ChatMessage_App = new SubscriptionResource("appCatalogs/teamsApps/{id}/installedToChats/getAllMessages", "Chat.Read.WhereInstalled", "Chat.ReadWrite.WhereInstalled");
        public readonly static SubscriptionResource Contact = new SubscriptionResource("contact", "Contacts.Read");
        public readonly static SubscriptionResource ConversationMember = new SubscriptionResource("chats/getAllMembers", "ChatMember.Read.All", "ChatMember.ReadWrite.All", "Chat.ReadBasic.All", "Chat.Read.All", "Chat.ReadWrite.All");
        public readonly static SubscriptionResource ConversationMember_Chat = new SubscriptionResource("chats/{id}/members", "ChatMember.Read.Chat*", "Chat.Manage.Chat*", "ChatMember.Read.All", "ChatMember.ReadWrite.All", "Chat.ReadBasic.All", "Chat.Read.All", "Chat.ReadWrite.All");
        public readonly static SubscriptionResource ConversationMember_App = new SubscriptionResource("appCatalogs/teamsApps/{id}/installedToChats/getAllMembers", "ChatMember.Read.WhereInstalled", "ChatMember.ReadWrite.WhereInstalled", "Chat.ReadBasic.WhereInstalled", "Chat.Read.WhereInstalled", "Chat.ReadWrite.WhereInstalled");
        public readonly static SubscriptionResource ConversationMember_Team = new SubscriptionResource("teams/{id}/members", "TeamMember.Read.All");
        public readonly static SubscriptionResource ConversationMember_TeamChannels = new SubscriptionResource("teams/{id}/channels/getAllMembers", "ChannelMember.Read.All");
        public readonly static SubscriptionResource DriveItem = new SubscriptionResource("driveitem", "Files.Read.All");
        public readonly static SubscriptionResource Event = new SubscriptionResource("event", "Calendars.Read");
        public readonly static SubscriptionResource Group = new SubscriptionResource("group", "Group.Read.All");
        public readonly static SubscriptionResource List = new SubscriptionResource("list", "Sites.Read.All");
        public readonly static SubscriptionResource Message = new SubscriptionResource("message", "Mail.Read");
        public readonly static SubscriptionResource OfferShiftRequest = new SubscriptionResource("teams/{id}/schedule/offerShiftRequests", "Schedule.Read.All", "Schedule.ReadWrite.All");
        public readonly static SubscriptionResource OpenShiftChangeRequest = new SubscriptionResource("teams/{id}/schedule/openShiftChangeRequests", "Schedule.Read.All", "Schedule.ReadWrite.All");
        public readonly static SubscriptionResource Printer = new SubscriptionResource("printer", "Printer.Read.All", "Printer.ReadWrite.All");
        public readonly static SubscriptionResource PrintTaskDefinition = new SubscriptionResource("printTaskDefinition", "PrintTaskDefinition.ReadWrite.All");
        public readonly static SubscriptionResource Security = new SubscriptionResource("security alert", "SecurityEvents.ReadWrite.All");
        public readonly static SubscriptionResource Shift = new SubscriptionResource("teams/{id}/schedule/shifts", "Schedule.Read.All", "Schedule.ReadWrite.All");
        public readonly static SubscriptionResource SwapShiftsChangeRequest = new SubscriptionResource("teams/{id}/schedule/swapShiftsChangeRequests", "Schedule.Read.All", "Schedule.ReadWrite.All");
        public readonly static SubscriptionResource Team = new SubscriptionResource("teams", "Team.ReadBasic.All", "TeamSettings.Read.All");
        public readonly static SubscriptionResource Team_Id = new SubscriptionResource("teams/{id}", "Team.ReadBasic.All", "TeamSettings.Read.All");
        public readonly static SubscriptionResource TimeOffRequest = new SubscriptionResource("teams/{id}/schedule/timeOffRequests", "Schedule.Read.All", "Schedule.ReadWrite.All");
        public readonly static SubscriptionResource TodoTask = new SubscriptionResource("todoTask", "Tasks.ReadWrite.All");
        public readonly static SubscriptionResource User = new SubscriptionResource("user", "User.Read.All");
        public readonly static SubscriptionResource VirtualEventWebinar = new SubscriptionResource("virtualEventWebinar", "VirtualEvent.Read.All");
        public readonly static SubscriptionResource VirtualEventTownhall = new SubscriptionResource("virtualEventTownhall", "VirtualEvent.Read.All");

        public SubscriptionResource(string name, params string[] roles)
        {
            Name = name;
            Roles = roles;
        }

        public string Name { get; }
        public string[] Roles { get; }
    }
    public class SubscriptionRequestData
    {
        public string? changeType { get; set; }//= "created",
        public string? notificationUrl { get; set; }//= "https://webhook.azurewebsites.net/api/send/myNotifyClient",
        public string? lifecycleNotificationUrl { get; set; } // = "https://webhook.azurewebsites.net/api/lifecycleNotifications",

        public string? resource { get; set; }//= "me/mailFolders('Inbox')/messages",
        public DateTimeOffset? expirationDateTime { get; set; }//= DateTimeOffset.Parse("2016-11-20T18:23:45.9356913Z"),
        public string? clientState { get; set; }//= "secretClientValue",
        public string? latestSupportedTlsVersion { get; set; } = "v1_2";
    }

    [Description("@odata.type: microsoft.graph.subscription")]
    public class SubscriptionResultData : EntityBase
    {
        public string? applicationId { get; set; }
        public string? changeType { get; set; }
        public string? clientState { get; set; }
        public string? creatorId { get; set; }
        public string? encryptionCertificate { get; set; }
        public string? encryptionCertificateId { get; set; }
        public string? expirationDateTime { get; set; } //": "String (timestamp)",
        [JsonIgnore]
        public DateTimeOffset ExpirationDateTime => DateTimeOffset.Parse(expirationDateTime!);
        public string? id { get; set; }
        public bool? includeResourceData { get; set; }
        public string? latestSupportedTlsVersion { get; set; }
        public string? lifecycleNotificationUrl { get; set; }
        public string? notificationQueryOptions { get; set; }
        public string? notificationUrl { get; set; }
        public string? notificationUrlAppId { get; set; }
        public string? resource { get; set; }

    }

    public class SubscriptionNotificationData
    {
        //"id": "lsgTZMr9KwAAA",
        //"subscriptionId":"{subscription_guid}",
        //"subscriptionExpirationDateTime":"2016-03-19T22:11:09.952Z",
        //"clientState":"secretClientValue",
        //"changeType":"created",
        //"resource":"users/{user_guid}@{tenant_guid}/messages/{long_id_string}",
        //"tenantId": "84bd8158-6d4d-4958-8b9f-9d6445542f95",
        //"resourceData":
        //{
        //  "@odata.type":"#Microsoft.Graph.Message",
        //  "@odata.id":"Users/{user_guid}@{tenant_guid}/Messages/{long_id_string}",
        //  "@odata.etag":"W/\"CQAAABYAAADkrWGo7bouTKlsgTZMr9KwAAAUWRHf\"",
        //  "id":"{long_id_string}"
        //}
    }
}
