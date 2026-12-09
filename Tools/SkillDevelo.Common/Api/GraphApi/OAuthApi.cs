using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SkillDevelo.Common.Api.GraphApi
{
    public class OAuthApi : ApiBase
    {
        private string _clientId;
        private string _clientSecret;
        private bool _renew = true;
        public static TimeSpan EXPIRATION_FRAME = TimeSpan.FromMinutes(1);
        public static readonly Uri MS_LOGIN_URL = new Uri("https://login.microsoftonline.com/");
        public Uri LoginUri { get; set; } = MS_LOGIN_URL;
        public string TenantId { get; private set; }
        public string Scope { get; private set; }

        public OAuthApi(ILogger<OAuthApi> logger, string clientId, string clientSecret, string scope, string tenantId) : base(logger)
        {
            _clientId = clientId;
            _clientSecret = clientSecret;
            Scope = scope;
            TenantId = tenantId;
        }
        public void UpdateScope(string scope)
        {
            if (Scope == scope) return;
            Scope = scope;
            _renew = true;
        }
        public void UpdateTenant(string tenantId)
        {
            if (TenantId == tenantId) return;
            TenantId = tenantId;
            _renew = true;
        }
        public async Task<JwtToken> GetAccessTokenAsync()
        {
            var uri = LoginUri
                .AppendPath(TenantId)
                .AppendPath("oauth2/v2.0/token");

            //JSON cannot be used, x-form-encoded is needed
            var body = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type",    "client_credentials"),
                new KeyValuePair<string, string>("client_id",     _clientId),
                new KeyValuePair<string, string>("client_secret", _clientSecret),
                new KeyValuePair<string, string>("scope",         Scope),
            });
            logger.LogTrace($"Getting access token");
            var req = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = body
            };
            var response = await SendRequestAsync(req);
            //var response = await PostJsonAsync(tokenUrl, body);
            await EnsureResponseStatus<string>(response);
            var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(JsonSerializerOptions);
            var token = doc.RootElement.GetProperty("access_token").GetString()!;
            if (String.IsNullOrEmpty(token))
            {
                logger.LogWarning("Access token not found");
                return null;
            }
            _renew = false;
            logger.LogTrace($"Access token acquired");
            var jwt = JwtToken.Parse(token);
            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.LogTrace("JWT token decoded: " + jwt.Plain);
            }
            return jwt;
        }

        public async Task<JwtToken> EnsureAuthenticatedAsync(HttpClient cli)
        {
            var token = GetTokenFromHeader(cli);
            //get only if needed
            if (_renew || token == null || token.ExpirationUtc < DateTime.UtcNow + EXPIRATION_FRAME)
                token = await GetAccessTokenAsync();
            cli.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            return token;
        }

        private static JwtToken GetTokenFromHeader(HttpClient cli)
        {
            var auth = cli.DefaultRequestHeaders.Authorization;
            if (auth == null)
                return null;
            return JwtToken.Parse(auth.Parameter);
        }
    }

    public static class UriExtensions
    {
        public static Uri AppendPath(this Uri uri, string pathPart)
        {
            if (String.IsNullOrWhiteSpace(pathPart))
                return uri;
            var path = uri.LocalPath;
            if (!path.EndsWith('/') && !pathPart.StartsWith('/'))
                path += "/";
            path += pathPart;
            return new Uri(uri, path);
        }
    }
}