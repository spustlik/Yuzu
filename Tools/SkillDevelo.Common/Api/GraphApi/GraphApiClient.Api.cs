using Microsoft.Extensions.Logging;
using SkillDevelo.Common.Api.ElevenLabs;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace SkillDevelo.Common.Api.GraphApi
{
    /// <summary>
    /// Client for MS Graph api, use direct call or .Servces and .BetaServices
    /// </summary>
    /// <remarks>
    /// Some OData queries can be more specific using operators like $top, $expand, $select, etc
    /// </remarks>
    /// !! polling is not allowed more than once per day!
    /// it should use subscriptions (web callback)
    /// POST https://graph.microsoft.com/v1.0/subscriptions
    /// !! beta, not recomendded to use in production
    /// You can use Graph API explorer, but warning, it is using logged-in user, not application authentication
    /// https://developer.microsoft.com/en-us/graph/graph-explorer

    public partial class GraphApiClient : ApiBase
    {
        private const string GRAPH_URL = "https://graph.microsoft.com";
        private OAuthApi _oAuthApi;
        public JsonSerializerOptions JsonOptions { get; private set; } = new JsonSerializerOptions()
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        };

        public GraphApiClient(ILoggerEx<GraphApiClient> logger, string tenantId, string clientId, string clientSecret) 
            : base(logger)
        {
            _oAuthApi = new OAuthApi(logger.CreateLoggerEx<OAuthApi>(), clientId, clientSecret, $"{GRAPH_URL}/.default", tenantId);
            Services = new ServicesApi(this);
            BetaServices = new BetaApi(this);
            Subscription = new SubscriptionApi(this);
        }

        public string GetUrl(ApiEndpoint endpoint)
        {
            return endpoint.GetUrl(GRAPH_URL);
        }

        private void Trace(string message, params object[] data)
        {
            Debug.WriteLine(message, data);
            logger?.LogTrace(message, data);
        }
        private void TraceContent(string method, ApiEndpoint endpoint, string content)
        {
            Trace($"{method} at {endpoint}", content);
        }

        private async Task EnsureSuccessStatusCode(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                Trace($"  Response {(int)response.StatusCode} ({response.StatusCode}) of {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri} {response.Content.Headers.ContentLength} ({response.Content.Headers.ContentType?.MediaType})");
            }
            try
            {
                response.EnsureSuccessStatusCode();
            }
            catch (HttpRequestException hex)
            {
                var m = $"Calling {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri} throwed error {hex.Message}";
                var ex = new HttpRequestException(hex.HttpRequestError, m, hex.InnerException, hex.StatusCode);
                await ex.AddErrorAsync(response);
                throw ex;
            }
        }

        public async Task<HttpResponseMessage> CallGraphApiAsync(ApiEndpoint endpoint, HttpRequestMessage request)
        {
            await _oAuthApi.EnsureAuthenticatedAsync(cli);
            if (request.RequestUri == null)
            {
                var url = GetUrl(endpoint);
                request.RequestUri = new Uri(url);
            }
            Trace($"Calling {request.Method} {endpoint}");
            var response = await SendRequestAsync(request);
            await EnsureSuccessStatusCode(response);
            Trace($"Response {request.Method} {endpoint}: {(int)response.StatusCode}, Content {response.Content.Headers.ContentLength} {response.Content.Headers.ContentType?.MediaType}");
            return response;
        }

        /// <summary>
        /// calls GET on endpoint, use string type of result if you need it, else JSON is used
        /// </summary>
        public async Task<TR> CallGetAsync<TR>(ApiEndpoint endpoint)
        {
            var request = new HttpRequestMessage { Method = HttpMethod.Get };
            var response = await CallGraphApiAsync(endpoint, request);
            var content = await response.Content.ReadAsStringAsync();
            TraceContent("GET", endpoint, content);
            if (typeof(TR) == typeof(string))
                return (TR)(object)content;
            return JsonSerializer.Deserialize<TR>(content)!;
            //return await JsonSerializer.DeserializeAsync<TR>(content);
            //return (await response.Content.ReadFromJsonAsync<TR>(JsonOptions))!;
        }

        /// <summary>
        /// calls POST on endpoint, use string type of result if you need it, else JSON is used
        /// </summary>
        public async Task<TR> CallPostAsync<TR, TD>(ApiEndpoint endpoint, TD payload)
        {
            var request = new HttpRequestMessage() { Method = HttpMethod.Post };
            var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);
            request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
            TraceContent("POST INP", endpoint, payloadJson);
            var response = await CallGraphApiAsync(endpoint, request);
            var content = await response.Content.ReadAsStringAsync();
            TraceContent("POST OUT", endpoint, content);
            if (typeof(TR) == typeof(string))
                return (TR)(object)content;
            return JsonSerializer.Deserialize<TR>(content)!;
        }

        public async Task<OData.EntityList<TD>?> GetNextOData<TD>(OData.EntityList<TD> data)
        {
            if (data.NextUrl == null || data.Count == 0)
                return default;
            var r = await CallGetAsync<OData.EntityList<TD>>(new ApiEndpoint(data.NextUrl) { Kind = ApiEndpointKind.FullUri });
            return r;
        }

        private async Task Demand(params string[] anyOfThisRoles)
        {
            var jwttoken = await _oAuthApi.EnsureAuthenticatedAsync(cli);
            if (jwttoken.HasRole(anyOfThisRoles))
                return;
            throw new Exception($"Calling of this API needs any of these roles: {string.Join(",", anyOfThisRoles)}");
        }

        public static string DateTimeToIso8601(DateTime dt) => dt.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ssZ");

    }

}

/*
 * Auth flow   Client Credentials(app-only, no user sign-in)
Token endpoint  login.microsoftonline.com/{tenantId}/oauth2/v2.0/ token
Scope https://graph.microsoft.com/.default
Base URL	https://graph.microsoft.com/v1.0/
Token caching	Cache the token and refresh only when expired — avoid fetching a new token on every call
Production tip	Use IHttpClientFactory instead of new HttpClient() to avoid socket exhaustion
Azure App Registration setup required:

Register an app in

*/

