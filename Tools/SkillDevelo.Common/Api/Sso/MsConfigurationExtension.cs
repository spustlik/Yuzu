using Microsoft.Extensions.Configuration;

namespace SkillDevelo.Common.Api.Sso
{
    public static class MsConfigurationExtension
    {
        public static (string clientId, string _dummy) GetMsSsoConfig(this IConfiguration configuration)
        {
            var s = configuration.GetSection("sso:microsoft");
            var clientId = s.GetValue("clientId", "(no client id)");
            return (clientId, _dummy: null!);
        }
    }
}
