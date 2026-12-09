using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.TeamsApp
{
    public class MessageData
    {
        [JsonPropertyName("type")] public string Type { get; set; } = "message";
        [JsonPropertyName("text")] public string Text { get; set; }
        [JsonPropertyName("from")] public RecipientData From { get; set; }
        [JsonPropertyName("conversation")] public ConversationData Conversation { get; set; }
        [JsonPropertyName("replyToId")] public string ReplyToId { get; set; }
        [JsonPropertyName("attachments")] public List<AttachmentData> Attachments { get; set; } = new List<AttachmentData>();
    }

    public class AttachmentData
    {
        public static readonly string ADAPTIVECARD_CONTENTTYPE = "application/vnd.microsoft.card.adaptive";
        [JsonPropertyName("contentType")] public string ContentType { get; set; }

        [JsonPropertyName("content")] public object Content { get; set; }
    }


    public class RecipientData
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
    }

    public class ConversationData
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }

    }

}
