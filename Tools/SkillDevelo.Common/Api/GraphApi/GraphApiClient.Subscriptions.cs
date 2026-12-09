using SkillDevelo.Common.Api.GraphApi.Subscriptions;

namespace SkillDevelo.Common.Api.GraphApi
{

    public partial class GraphApiClient
    {
        public SubscriptionApi Subscription { get; }
        public class SubscriptionApi
        {
            private GraphApiClient api;

            public SubscriptionApi(GraphApiClient api)
            {
                this.api = api;
            }
            //for more https://learn.microsoft.com/en-us/graph/api/subscription-post-subscriptions?view=graph-rest-1.0

            /* YOUR ENDPOINT https://learn.microsoft.com/en-us/graph/change-notifications-delivery-webhooks
                - If your endpoint is able to process the notification within the 3-second window, it should return a 200 OK status code to Microsoft Graph.
                - Otherwise, we recommend to validate and persist the notification in a queue on your endpoint and return 202 Accepted status code within the 3-second window.
                - If the notification isn't processed or queued, return a 5xx class code to indicate an error so that Microsoft Graph can retry the notification.
              When you create your subscription, an access token is sent to your endpoint. This access token is used only to check the validity of your endpoint and has a lifecycle different from your change notification subscription. This access token generally expires within 1 hour.
                Microsoft Graph checks the request.
                - If the request is valid, Microsoft Graph sends a validation token to the notification URL for the client app to validate the notification URL.
                - If the request is invalid, Microsoft Graph sends an error response with an error code and details.
              When the client receives the notification URL validation request, the client responds with the validation token in plain text.
                - POST https://{notificationUrl}?validationToken={opaqueTokenCreatedByMicrosoftGraph}
                - return opaqueTokenCreatedByMicrosoftGraph as text/plain

             */
            public async Task<SubscriptionResultData> CreateIfNotExists(SubscriptionResource resource, string clientState, string url, TimeSpan duration)
            {
                await api.Demand(resource.Roles);
                try
                {
                    var r = await Create(new SubscriptionRequestData()
                    {
                        clientState = clientState,
                        changeType = "created,updated",
                        notificationUrl = url,
                        expirationDateTime = DateTimeOffset.Now.Add(duration),
                        resource = resource.Name
                    });
                    return r;
                }
                catch (HttpRequestException hex)
                {
                    if (hex.StatusCode == System.Net.HttpStatusCode.Conflict  //by doc
                        || hex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    {
                        //there is limit for App and Resource to 1 subscription, so we can get it and return it
                        var all = await GetList().GetAllData();
                        var f = all.FirstOrDefault(s => s.resource == resource.Name); //&& s.clientState == clientState null!!
                        if (f != null) return f;
                    }
                    throw;
                }
            }
            public async Task<SubscriptionResultData> Create(SubscriptionRequestData request)
            {
                //clientState property is required

                var r = await api.CallPostAsync<SubscriptionResultData, SubscriptionRequestData>($"subscriptions", request);
                return r;
            }
            public async Task<Paged<SubscriptionResultData>> GetList()
            {
                //no OData query supported
                var r = await api.CallGetAsync<OData.EntityList<SubscriptionResultData[]>>($"subscriptions");
                return r.ToPaged(api);
            }
            public async Task<SubscriptionResultData> Get(string id)
            {
                var r = await api.CallGetAsync<SubscriptionResultData>($"subscriptions/{id}");
                return r;
            }
            public async Task Delete(string id)
            {
                var request = new HttpRequestMessage() { Method = HttpMethod.Delete };
                var _ = await api.CallGraphApiAsync($"subscriptions/{id}", request);
            }

            //Update (SubscriptionRequestData request)
            //  PATCH /subscriptions/{id}
            //Reauthorize 
            //  POST /subscriptions/{subscriptionsId}/reauthorize
        }
    }
}
