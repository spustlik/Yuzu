using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.TeamsApp
{

    public class WebEventBase
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; } //"message",
        [JsonPropertyName("serviceUrl")] public string ServiceUrl { get; set; } //"https://smba.trafficmanager.net/emea/a5d57af5-5d5c-4736-a0bd-2974d78d9bb8/",
        [JsonPropertyName("conversation")] public WebEventConversation Conversation { get; set; }
        //common message+invoke
        [JsonPropertyName("channelId")] public string ChannelId { get; set; } //"msteams",
        [JsonPropertyName("timestamp")] public DateTimeOffset Timestamp { get; set; } // "2026-09-09T16:30:45.7628886Z",
        [JsonPropertyName("localTimestamp")] public DateTimeOffset LocalTimestamp { get; set; } //"2026-09-09T18:30:45.7628886+02:00",
        [JsonPropertyName("from")] public WebEventRecipient From { get; set; }
        [JsonPropertyName("recipient")] public WebEventRecipient Recipient { get; set; }
        [JsonPropertyName("entities")] public WebEventEntity[] Entities { get; set; }
        [JsonPropertyName("channelData")] public WebEventChannelData ChannelData { get; set; }
        [JsonPropertyName("locale")] public string Locale { get; set; } //"cs-CZ",
        [JsonPropertyName("localTimezone")] public string LocalTimezone { get; set; } //"Europe/Berlin"

    }

    /************* Web event INVOKE ********************/
    public class WebEventInvoke : WebEventBase
    {
        [JsonPropertyName("replyToId")] public string ReplyToId { get; set; }
        [JsonPropertyName("value")] public WebEventInvokeValue Value { get; set; }
    }

    public class WebEventInvokeValue
    {
        [JsonPropertyName("trigger")] public string Trigger { get; set; } //"manual"
        [JsonPropertyName("action")] public WebEventInvokeAction Action { get; set; }
        [JsonPropertyName("data")] public JsonObject Data { get; set; }
        [JsonPropertyName("context")] public JsonObject Context { get; set; }

    }
    public class WebEventInvokeAction
    {
        [JsonPropertyName("type")] public string Type { get; set; } //"Action.Execute",
        [JsonPropertyName("title")] public string Title { get; set; } //text of action
        [JsonPropertyName("data")] public JsonObject Data { get; set; } //copied from AdaptiveCard data
        public T DataAs<T>() => JsonSerializer.Deserialize<T>(Data);
    }

    public class AdaptiveCardActionExecute
    {
        [JsonPropertyName("actionId")] public string ActionId { get; set; }
        [JsonPropertyName("userResponse")] public string UserResponse { get; set; }
    }

    /************* Web event MESSAGE ********************/
    public class WebEventMessage : WebEventBase
    {
        [JsonPropertyName("text")] public string Text { get; set; }
        [JsonPropertyName("textFormat")] public string TextFormat { get; set; }
        [JsonPropertyName("attachments")] public WebEventAttachment[] Attachments { get; set; }
    }

    public class WebEventAttachment
    {
        [JsonPropertyName("contentType")] public string ContentType { get; set; } //"text/html",
        [JsonPropertyName("content")] public string Content { get; set; }
    }

    public class WebEventRecipient
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("aadObjectId")] public string AadObjectId { get; set; }

    }

    public class WebEventConversation
    {
        [JsonPropertyName("conversationType")] public string ConversationType { get; set; } //"personal",
        [JsonPropertyName("tenantId")] public string TenantId { get; set; } //"a5d57af5-5d5c-4736-a0bd-2974d78d9bb8",
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
    }

    public class WebEventEntity
    {
        [JsonPropertyName("locale")] public string Locale { get; set; } //"cs-CZ",
        [JsonPropertyName("country")] public string Country { get; set; }//"CZ",
        [JsonPropertyName("platform")] public string Platform { get; set; } //"Windows",
        [JsonPropertyName("timezone")] public string Timezone { get; set; } //"Europe/Berlin",
        [JsonPropertyName("type")] public string Type { get; set; }//"clientInfo"
    }
    public class WebEventChannelData
    {
        [JsonPropertyName("tenant")] public WebEventTenant Tenant { get; set; }
        [JsonPropertyName("app")] public WebEventApp App { get; set; }
        // invoke: "source": { "name": "message"},
        // invoke: "legacy": { "replyToId": "..." } }

        public class WebEventApp
        {
            [JsonPropertyName("id")] public string Id { get; set; }
            [JsonPropertyName("version")] public string Version { get; set; }
        }
        public class WebEventTenant
        {
            [JsonPropertyName("id")] public string Id { get; set; }
        }
    }
}