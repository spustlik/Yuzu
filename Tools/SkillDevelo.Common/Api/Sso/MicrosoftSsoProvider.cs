using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.Sso
{
    public class MicrosoftSsoProvider : ISsoProvider
    {
        public string Name { get; set; } = nameof(MicrosoftSsoProvider);
        public record struct Metadata(string authorizationEndpoint, string endSessionEndpoint, DateTime expiresAt, SecurityKey[] Keys);

        class MetadataJson
        {
            [JsonPropertyName("authorization_endpoint")] public string? Authorization_endpoint { get; set; }
            [JsonPropertyName("end_session_endpoint")] public string? End_session_endpoint { get; set; }
            [JsonPropertyName("jwks_uri")] public string? Jwks_uri { get; set; }
        }
        private Metadata _metadata;
        //if needed to change, it can be refactored to load from config/ctor and create url dynamically
        private static string tenantId = "common";
        private string metadataUrl = $"https://login.microsoftonline.com/{tenantId}/v2.0/.well-known/openid-configuration";

        //configured
        private string clientId;

        public MicrosoftSsoProvider(IConfiguration configuration)
        {
            var cfg = configuration.GetMsSsoConfig();
            clientId = cfg.clientId;
        }
        public MicrosoftSsoProvider(string clientId)
        {
            this.clientId = clientId;
        }
        public async Task<Metadata> EnsureMetadata()
        {
            if (_metadata == default || _metadata.expiresAt < DateTime.UtcNow)
            {
                //_metadata=
                var cli = new HttpClient();
                var resp = await cli.GetAsync(metadataUrl);
                resp.EnsureSuccessStatusCode();
                var md = await resp.Content.ReadFromJsonAsync<MetadataJson>();

                resp = await cli.GetAsync(md!.Jwks_uri);
                resp.EnsureSuccessStatusCode();
                var jwks = await resp.Content.ReadFromJsonAsync<JsonWebKeySet>();
                //var jwks = new JsonWebKeySet(jwksJson);
                //jwks.
                //ICollection<SecurityKey> signingKeys = jwks.GetSigningKeys();
                var keys = jwks!.GetSigningKeys().ToArray();
                _metadata = new Metadata(md!.Authorization_endpoint!, md.End_session_endpoint!, DateTime.UtcNow.AddMinutes(30), keys);

            }
            return _metadata;
        }

        private static ConcurrentDictionary<string, DateTime> _lastNonces = new();
        private string GetNonce()
        {
            var n = new Random().Next(0x10000000).ToString("X8");
            _lastNonces.TryAdd(n, DateTime.UtcNow.AddMinutes(15));
            return n;
        }
        private bool CheckNonce(string nonce)
        {
            var toRemove = _lastNonces.Where(x => x.Value < DateTime.UtcNow).ToArray();
            foreach (var it in toRemove)
                _lastNonces.Remove(it.Key, out _);
#if DEBUG
            return _lastNonces.ContainsKey(nonce);
#else
            return _lastNonces.Remove(nonce); //was there and not removed by expiration
#endif
        }

        async Task<SsoUrl> ISsoProvider.GetAuthEndpoint(string serverRedirectUrl, string state, Dictionary<string, string> options)
        {
            //https://docs.microsoft.com/en-us/azure/active-directory/develop/v2-oauth2-auth-code-flow
            //TODO:
            //https://docs.microsoft.com/en-us/azure/active-directory/develop/v2-oauth2-implicit-grant-flow#getting-access-tokens-silently-in-the-background
            //https://www.oauth.com/oauth2-servers/access-tokens/refreshing-access-tokens/
            var metadata = await EnsureMetadata();
            //The request must include the openid scope in the scope parameter.
            //The response_type parameter must include id_token.
            //The request must include the nonce parameter.
            var nonce = GetNonce();
            var authUrl = metadata.authorizationEndpoint +
                $"?client_id={clientId}" +
                $"&response_type=id_token" + //??? can be "code" -- same as BCAS? error:  Proof Key for Code Exchange is required for cross-origin authorization code redemption.
                $"&redirect_uri={WebUtility.UrlEncode(serverRedirectUrl)}" +
                $"&response_mode=form_post" +
                $"&scope={WebUtility.UrlEncode("openid profile email")}" + //offline_access https://graph.microsoft.com/mail.read
                $"&state={WebUtility.UrlEncode(state)}" +
                $"&nonce={nonce}"
            ;
            if (options.ContainsKey("prompt"))
            {
                authUrl += $"&prompt=select_account";
            }
            var result = new SsoUrl(Name, authUrl, metadata.endSessionEndpoint);
            return result;
        }

        record MsProviderData(string idToken, string code);
        async Task<SsoResult> ISsoProvider.ProcessForm(Dictionary<string, string> form)
        {
            form.TryGetValue("state", out var state);
            //using id_token (see above)
            form.TryGetValue("id_token", out var idToken);
            if (!String.IsNullOrEmpty(idToken))
                return new SsoResult(state, new MsProviderData(idToken, null!));
            //but for sure...
            form.TryGetValue("code", out var code);
            if (!String.IsNullOrEmpty(code))
                return new SsoResult(state, new MsProviderData(null!, code));
            return null!;
        }

        async Task<SsoAuthorizeResult> ISsoProvider.Authorize(SsoResult res)
        {
            if (res.ProviderData is not MsProviderData data)
                throw new InvalidOperationException($"Provider data is to compatible");
            if (!String.IsNullOrWhiteSpace(data.idToken))
            {
                var r = await ValidateToken(data.idToken);
                if (!r.IsValid)
                    throw new Exception($"Given token is not valid, or cannot be validated: {r.Exception?.Message}");
                if (!r.Claims.TryGetValue(JwtRegisteredClaimNames.Nonce, out var nonce))
                    throw new Exception($"Token is not containing nonce to validate");
                if (!CheckNonce(nonce + ""))
                    throw new Exception($"Token nonce is not valid");
                return new SsoAuthorizeResult(r.Claims.ToDictionary(x => x.Key, x => x.Value.ToString()), Name);
            }
            //code is also jwt?
            //if (!string.IsNullOrWhiteSpace(data.code))
            //    return await AuthorizeFromCode(data.code, data.state);
            throw new InvalidOperationException($"Bad authorization data");
        }

        private async Task<TokenValidationResult> ValidateToken(string jwt)
        {
            var metadata = await EnsureMetadata();
            var handler = new JsonWebTokenHandler();
            var validateParameters = new TokenValidationParameters
            {
                ValidateAudience = true,
                ValidAudience = clientId,
                ValidateIssuer = false,
                //ValidIssuers = new[] { openidconfig.Issuer.Replace("{tenantid}", this.TenantId) },

                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = metadata.Keys,
                RequireExpirationTime = true,
                ValidateLifetime = true,
                RequireSignedTokens = true,
            };

            return await handler.ValidateTokenAsync(jwt, validateParameters);
        }
    }
}
