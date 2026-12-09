using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using System.Security.Claims;

namespace SkillDevelo.Common.Api.Sso
{

    public interface ISsoProviderFactory
    {
        ISsoProvider Create(string providerName);
    }
    public interface ISsoProvider
    {
        string Name { get; set; }
        Task<SsoAuthorizeResult> Authorize(SsoResult res);
        Task<SsoUrl> GetAuthEndpoint(string serverRedirectUrl, string state, Dictionary<string, string> options);
        Task<SsoResult> ProcessForm(Dictionary<string, string> form);
    }

    public class SsoResult
    {
        public static readonly int ERR_INVALIDPROVIDER = 1;
        public static readonly int ERR_UNKNOWNUSER = 2;
        public static readonly int ERR_FROMSSO = 99;
        public string? Error { get; }
        public int ErrorCode { get; }
        //not set when error>0:
        public object? ProviderData { get; }
        public string State { get; }


        protected SsoResult(string state) => State = state;
        public SsoResult(string state, string error, int errorCode) : this(state)
        {
            Error = error;
            ErrorCode = errorCode;
        }
        public SsoResult(string state, object providerData) : this(state)
        {
            ProviderData = providerData;
        }

        public void Deconstruct(out object token, out object url)
        {
            throw new NotImplementedException();
        }
    }

    public record SsoAuthorizeResult(IDictionary<string, string> Claims, string ProviderName);

    public record SsoUrl(string? ProviderName, string? LoginUrl, string? LogoutUrl);

    public class SsoProviderFactory : ISsoProviderFactory
    {
        private readonly IServiceProvider serviceProvider;
        public SsoProviderFactory(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }
        ISsoProvider ISsoProviderFactory.Create(string providerName)
        {
            var r = serviceProvider.GetKeyedService<ISsoProvider>(providerName);
            r?.Name = providerName;
            return r ?? throw new InvalidOperationException($"SSO provider '{providerName}' cannot be created");
        }
    }

    public static class SsoExtensions
    {
        public static IServiceCollection AddSsoProviders(this IServiceCollection services, bool skipAdding = false)
        {
            services.AddSingleton<ISsoProviderFactory, SsoProviderFactory>();
            if (!skipAdding)
            {
                services.AddKeyedSingleton<ISsoProvider, MicrosoftSsoProvider>("microsoft");
            }
            return services;
        }
        public async static Task<SsoUrl> GetAuthEndpoint(this ISsoProvider provider, string serverRedirectUrl, string state, bool promptAccount = false, string? externalTenant = null)
        {
            var opts = new Dictionary<string, string>();
            if (promptAccount)
                opts.Add("prompt", "true");
            if (!string.IsNullOrWhiteSpace(externalTenant))
                opts.Add("externalTenant", externalTenant);
            return await provider.GetAuthEndpoint(serverRedirectUrl, state, opts);
        }

        public static async Task<(SsoResult result, ISsoProvider ssoprovider)> ProcessLandingForm(this ISsoProviderFactory factory,
            string provider,
            IEnumerable<KeyValuePair<string, StringValues>> formValues)
        {
            var form = formValues.ToDictionary(p => p.Key, p => p.Value.ToString(), StringComparer.InvariantCultureIgnoreCase);
            form.TryGetValue("state", out var state);
            var ssoprovider = factory.Create(provider);
            if (ssoprovider == null)
            {
                var result = new SsoResult(state, "Invalid sso provider", SsoResult.ERR_INVALIDPROVIDER);
                return (result, null!);
            }
            form.TryGetValue("error", out var error);
            if (!String.IsNullOrEmpty(error))
            {
                var result = new SsoResult(state, error, SsoResult.ERR_FROMSSO);
                return (result, ssoprovider);
            }
            else
            {
                var result = await ssoprovider.ProcessForm(form);
                return (result, ssoprovider);
            }
        }

    }
}
