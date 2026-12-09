using System.Text.Json;
using System.Text.Json.Nodes;

namespace SkillDevelo.Common.Api.TeamsApp
{
    public class TeamsAppWebHookProcessor
    {
        public async Task<TeamsActivity?> ReadEvent(HttpRequestWrap req)
        {
            /*
            HEADERS:
                x-ms-conversation-id: a:1AhMlA2jKyM-jCTe_1vZiEQbibEPDt59GC3GJ7u-ADjgnOOV3PgAKz_g2WfahaBzf_nOItKiy13aKHyg-PGuWJLmeQP9xQ3a4OKN4spFvs444Q0YnGiHINFhWVGKut3Vc
                x-ms-tenant-id: a5d57af5-5d5c-4736-a0bd-2974d78d9bb8
            JSON:
              "serviceUrl": "https://smba.trafficmanager.net/emea/a5d57af5-5d5c-4736-a0bd-2974d78d9bb8/",
              "conversation": {
                "tenantId": "a5d57af5-5d5c-4736-a0bd-2974d78d9bb8",
                "id": "a:1AhMlA2jKyM-jCTe_1vZiEQbibEPDt59GC3GJ7u-ADjgnOOV3PgAKz_g2WfahaBzf_nOItKiy13aKHyg-PGuWJLmeQP9xQ3a4OKN4spFvs444Q0YnGiHINFhWVGKut3Vc"
              "app": {
                "id": "114b8c38-b7f1-4c8f-84eb-163c8de5e8a5",
                "version": "1.0.2"
            */
            var stream = await req.ReadStreamAsync();
            var json = JsonSerializer.Deserialize<JsonObject>(stream)!;
            var data = GetDataFromJson(json);
            if (data == null) return null;
            var activity = new TeamsActivity(req.Authorization, data);
            return activity;
        }

        private WebEventBase? GetDataFromJson(JsonObject json)
        {
            //https://learn.microsoft.com/en-us/azure/bot-service/rest-api/bot-framework-rest-connector-send-and-receive-messages?view=azure-bot-service-4.0
            json.TryGetPropertyValue("type", out var typeProp);
            if (typeProp == null)
                return null;
            var type = typeProp.GetValue<string>();
            if (type == "message")
                return JsonSerializer.Deserialize<WebEventMessage>(json);
            if (type == "invoke")
                return JsonSerializer.Deserialize<WebEventInvoke>(json);
            //TODO:
            //  "type": "conversationUpdate",
            //  "type": "installationUpdate",
            //https://learn.microsoft.com/en-us/microsoftteams/platform/bots/how-to/conversations/subscribe-to-conversation-events?tabs=dotnet#message-reaction-events
            return JsonSerializer.Deserialize<WebEventBase>(json);
        }
    }

    public class TeamsActivity
    {
        public WebEventBase EventData { get; }
        public string ServiceUrl => EventData.ServiceUrl;
        public string ConversationId => EventData.Conversation.Id;

        public TeamsActivity(string auth, WebEventBase eventData)
        {
            EventData = eventData;
        }

    }
}