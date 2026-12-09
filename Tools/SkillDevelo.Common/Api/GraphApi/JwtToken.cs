using System.Text;
using System.Text.Json.Nodes;

namespace SkillDevelo.Common.Api.GraphApi
{
    public class JwtToken
    {
        public string? Token { get; private set; }
        public DateTime ExpirationUtc { get; private set; }
        public string[] Roles { get; private set; } = [];
        public JsonNode? Plain { get; private set; }

        private HashSet<string> _cachedRoles = null!;
        public bool HasRole(params string[] anyOfThisRoles)
        {
            if (_cachedRoles == null)
                _cachedRoles = Roles.Select(r => r.ToLowerInvariant()).ToHashSet();
            anyOfThisRoles = anyOfThisRoles.Select(r => r.ToLowerInvariant()).ToArray();
            return anyOfThisRoles.Any(r => _cachedRoles.Contains(r));
        }
        public static JwtToken Parse(string token)
        {
            try
            {
                //3 skupiny dat, bereme 2
                var parts = token.Split(new[] { '.' }, 3);
                var base64 = parts[1];
                while (base64.Length % 4 != 0)
                    base64 += "=";
                var json = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
                var data = JsonObject.Parse(json)!;
                var exp = data["exp"]?.GetValue<long>();
                var roles = data["roles"]?.AsArray().Select(r => r?.GetValue<string>()).ToArray();
                var expirationUtc = DateTimeOffset.FromUnixTimeSeconds(exp ?? 0).DateTime;
                expirationUtc = new DateTime(expirationUtc.Ticks, DateTimeKind.Utc);
                return new JwtToken { Token = token, ExpirationUtc = expirationUtc, Roles = roles!, Plain = data };
            }
            catch (Exception e)
            {
                throw new FormatException($"Error parsing auth token", e);
            }
        }


    }
}

