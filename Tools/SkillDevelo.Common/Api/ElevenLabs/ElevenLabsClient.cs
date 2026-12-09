using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace SkillDevelo.Common.Api.ElevenLabs
{
    public class ElevenLabsClient : ApiBase
    {
        private const string apiUrl = "https://api.elevenlabs.io";

        public ElevenLabsClient(ILogger<ElevenLabsClient> logger, string apiKey) : base(logger)
        {
            cli.BaseAddress = new Uri(apiUrl);
            cli.DefaultRequestHeaders.Add("xi-api-key", apiKey);
        }

        public record SuToken(string token, DateTime expiration);
        public async Task<SuToken> CreateSingleUseToken(SingleUseTokenType tokenType = SingleUseTokenType.realtime_scribe)
        {
            var url = $"/v1/single-use-token/{tokenType}";
            using var resp = await PostJsonAsync<object>(url, null!);
            await EnsureResponseStatus<ResponseError>(resp, err => err.Error);
            var result = await resp.Content.ReadFromJsonAsync<SingleUseTokenResponse>();
            //by doc it expires in 15 minutes;
            return new SuToken(result?.Token!, DateTime.Now.AddMinutes(14));
        }
    }
}