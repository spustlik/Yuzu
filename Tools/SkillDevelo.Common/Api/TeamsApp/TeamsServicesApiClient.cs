using Microsoft.Extensions.Logging;
using SkillDevelo.Common.Api.GraphApi;

namespace SkillDevelo.Common.Api.TeamsApp
{

    public class TeamsServicesApiClient : ApiBase
    {
        public OAuthApi OAuthApi { get; }
        public TeamsServicesApiClient(ILoggerEx<TeamsServicesApiClient> logger, string clientId, string clientSecret, string tenantId) : base(logger)
        {
            var scope = "https://api.botframework.com/.default";
            //var scope = "https%3A%2F%2Fapi.botframework.com%2F.default";
            OAuthApi = new OAuthApi(logger.CreateLoggerEx<OAuthApi>(), clientId, clientSecret, scope, tenantId);
            cli.DefaultRequestHeaders.Add("User-Agent", ApiName);
            //multi tenant: (not working)
            //_oAuthApi.LoginUri = new Uri(OAuthApi.MS_LOGIN_URL, "botframework.com");            
        }

        //more: https://learn.microsoft.com/en-us/azure/bot-service/rest-api/bot-framework-rest-connector-api-reference?view=azure-bot-service-4.0
        public async Task SendMessageAsync(TeamsActivity activity, string text, string replyToId)
        {
            var serviceUrl = activity.ServiceUrl;
            //serviceUrl = "https://smba.trafficmanager.net/emea/";
            var msg = new MessageData()
            {
                Text = text,
                //From = new RecipientData()
                //{
                //    Id = "1",
                //    Name = GetType().Name
                //},
                Conversation = new ConversationData()
                {
                    Id = activity.ConversationId,
                    Name = "Konverzace"
                },
                ReplyToId = replyToId
            };
            //cli.base not works
            await SendMessageAsync(msg, serviceUrl);
        }
        public async Task SendMessageAsync(MessageData message, string serviceUrl, string activityId = null)
        {
            //if activityId is null, it will create new topic, or send leave message, etc
            var uri = new Uri(serviceUrl)
                    .AppendPath($"v3/conversations/{message.Conversation.Id}/activities")
                    .AppendPath(activityId);
            await OAuthApi.EnsureAuthenticatedAsync(cli);
            //probably not needed, but for sure
            //var req = CreatePostRequest(uri.ToString(), msg);
            //req.Headers.Authorization = cli.DefaultRequestHeaders.Authorization;
            //var response = await SendRequestAsync(req);
            var response = await PostJsonAsync(uri.ToString(), message);
            await EnsureResponseStatus<string>(response);
            //returns 201
        }
    }

}
