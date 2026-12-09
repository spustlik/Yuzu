using System.Runtime.CompilerServices;

namespace SkillDevelo.Common.Api.GraphApi
{
    [InterpolatedStringHandler]
    public struct ApiEndpoint
    {
        public const string VERSION_CURRENT = "v1.0";
        public const string VERSION_BETA = "beta";
        private const string BETA = "β";
        public string Endpoint { get; private set; }
        public string Version { get; private set; }
        public ApiEndpointKind Kind { get; set; } = ApiEndpointKind.Versioned;

        #region handler for InterpolatedStringHandler
        //call top get template
        private List<string>? _literals = null;
        private string? GetParamType(Type type)
        {
            if (type.IsPrimitive) //string is not primitive, but it is ok
                return type.Name;
            return "{-}";
        }
        public string GetInterpolatedTemplate()
        {
            if (_literals == null)
                return GetUrl("");
            return String.Join("", _literals);
        }

        private void AppendString(string? s, string? lit)
        {
            if (s == null) return;
            if (Endpoint == null)
            {
                Version = VERSION_CURRENT;
                if (s.StartsWith(BETA))
                {
                    s = s.Substring(BETA.Length);
                    Version = VERSION_BETA;
                }
                Endpoint = s;
            }
            else
            {
                Endpoint = Endpoint + s;
            }
            if (_literals == null) _literals = new List<string>();
            _literals.Add(lit ?? "{-}");
        }
        //in ctor len of literal, count of params
        public ApiEndpoint(int interpolatedLiteralLength, int interpolatedFormattedCount)
        {
            Endpoint = null!;
            Version = VERSION_CURRENT;
        }
        //called for each string literal
        public void AppendLiteral(string s)
        {
            AppendString(s, s);
        }

        //called for each param
        public void AppendFormatted<T>(T t)
        {
            AppendString(t?.ToString(), GetParamType(typeof(T)));
        }
        public void AppendFormatted<T>(T t, string format) where T : IFormattable
        {
            AppendString(t?.ToString(format, null), GetParamType(typeof(T)));
        }
        public void AppendFormatted<T>(T t, int alignment, string format) where T : IFormattable
        {
            var formatString = $"{alignment}:{format}";
            AppendString(string.Format($"{{0,{formatString}}}", t), GetParamType(typeof(T)));
        }

        #endregion
        public ApiEndpoint(string endpoint, string version = VERSION_CURRENT)
        {
            if (endpoint.StartsWith(BETA))
            {
                endpoint = endpoint.Substring(BETA.Length);
                if (version == VERSION_CURRENT)
                    version = VERSION_BETA;
            }
            Endpoint = endpoint;
            Version = version;
        }
        public ApiEndpoint(string endpoint, bool isBeta) :
            this(endpoint, isBeta ? VERSION_BETA : VERSION_CURRENT)
        {
        }

        public static implicit operator ApiEndpoint(string endpoint) => new ApiEndpoint(endpoint);
        public override string ToString()
        {
            var v = Endpoint;
            if (Kind == ApiEndpointKind.Versioned && Version != VERSION_CURRENT)
                v = $"…/{Version}/{Endpoint}";
            if (Kind == ApiEndpointKind.FullPath)
                v = $"://{Endpoint}";
            //if (Kind == ApiEndpointKind.FullUri)
            //    v = Endpoint;
            return v;
        }

        public string GetUrl(string baseUrl)
        {
            string combine(params string[] parts)
            {
                return string.Join("/", parts.Select(x => x.TrimEnd('/')).Where(x => !String.IsNullOrWhiteSpace(x)));
            }
            switch (Kind)
            {
                case ApiEndpointKind.FullUri:
                    return Endpoint;
                case ApiEndpointKind.FullPath:
                    return combine(baseUrl, Endpoint);
                case ApiEndpointKind.Versioned:
                default:
                    return combine(baseUrl, Version, Endpoint);
            }
        }
    }


    /// <summary>
    /// simple helper to use endpoint as string or 
    /// for beta or another version new GraphApiEndpoint(myendpoint,true)
    /// or "myuri"+true
    /// </summary>
    public enum ApiEndpointKind
    {
        Versioned,
        FullPath,
        FullUri
    }

}

