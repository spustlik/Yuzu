using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Web;


#if NET
#endif

namespace SkillDevelo.Common.Api
{
    public abstract class ApiBase
    {
        protected HttpClient cli = new HttpClient();
        //logging basic req/resp using Information, req/resp content using Debug
        protected ILogger logger; //Trace->Debug->Information->Warning->Error->Critical
        public static JsonSerializerOptions DefaultJsonSerializerOptions { get; set; } = new JsonSerializerOptions();
        public JsonSerializerOptions JsonSerializerOptions { get; set; }
        public UrlQueryEncoder UrlQueryEncoder { get; set; } = new UrlQueryEncoder();
        public string ApiName { get; set; }
        public IApiTracer? Tracer { get; set; }
        protected ApiBase(ILogger logger)
        {
            this.logger = logger;
            if (ApiName == null)
                ApiName = this.GetType().Name;
            
            JsonSerializerOptions = new JsonSerializerOptions(DefaultJsonSerializerOptions);
        }

        protected async Task EnsureResponseStatus<TError>(HttpResponseMessage response, Func<TError, string>? getErrorText = null, [CallerMemberName] string? callerMethod = null)
        {
            if (response.IsSuccessStatusCode)
                return;
            string? text = null;
            TError? error = default;
            if (response.Content.Headers.ContentLength > 0)
            {
                if (typeof(TError) == typeof(object) || typeof(TError) == typeof(string) || response.Content.Headers.ContentType?.MediaType != "application/json")
                {
                    text = await response.Content.ReadAsStringAsync();
                }
                else
                {
                    var content = await response.Content.ReadAsStreamAsync();
                    try
                    {
                        error = await JsonSerializer.DeserializeAsync<TError>(content, JsonSerializerOptions);
                    }
                    catch
                    {
                        //ignore JSON parse error
                    }
                    if (error != null)
                    {
                        text = getErrorText?.Invoke(error);
                    }
                }
            }
            var msg = $"Call {ApiName} {callerMethod} ({response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.LocalPath}) {(int)response.StatusCode} {response.ReasonPhrase}";
            if (text?.Length < 200)
                msg += "\n" + text;
            var ex = new ApiException<TError>(ApiName, msg);
            if (text != null) ex.Data["Description"] = text;
            ex.ErrorMessage = error!;
            throw ex;
        }

        protected async Task<HttpResponseMessage> PostJsonAsync<T>(string uri, T request) where T : class
        {
            HttpRequestMessage httpRequest = CreatePostRequest(uri, request);
            HttpResponseMessage httpResp = await SendRequestAsync(httpRequest);
            return httpResp;
        }

        protected async Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage httpRequest, HttpCompletionOption completionOption = HttpCompletionOption.ResponseContentRead)
        {
            var id = Guid.NewGuid();
            if (Tracer != null)
                await Tracer.Trace(new ApiTrace(Id: id, ApiName, Result: "~WAIT", Request: httpRequest, Response: null));
            await LogRequest(httpRequest);
            var httpResp = await cli.SendAsync(httpRequest, completionOption);
            if (Tracer != null)
                await Tracer.Trace(new ApiTrace(Id: id, ApiName, Result: httpResp.StatusCode.ToString(), Request: httpRequest, Response: httpResp));
            await LogResponse(httpResp);
            return httpResp;
        }

        protected HttpRequestMessage CreatePostRequest<T>(string uri, T request) where T : class
        {
            var content = (request == default) ? null : JsonContent.Create(request, null, JsonSerializerOptions);
            return new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = content
            };
        }

        protected async Task LogRequest(HttpRequestMessage httpRequest)
        {
            logger.LogInformation($"{ApiName} Request: {httpRequest.Method} {httpRequest.RequestUri}");
            LogHeaders(httpRequest.Headers);
            if (httpRequest.Content == null || !logger.IsEnabled(LogLevel.Trace))
                return;
            //await httpRequest.Content.LoadIntoBufferAsync();
            var body = await GetBufferedHttpContentString(httpRequest.Content);
            logger.LogTrace($"{ApiName} Request body: {body}");
        }

        protected async Task LogResponse(HttpResponseMessage httpResponse)
        {
            logger.LogInformation($"{ApiName} Response: {(int)httpResponse.StatusCode} {httpResponse.ReasonPhrase}");
            LogHeaders(httpResponse.Headers);
            if (httpResponse.Content == null)
                return;
            logger.LogInformation($"{ApiName} Response body: {httpResponse.Content.Headers.ContentLength} bytes ({httpResponse.Content.Headers.ContentType})");
            if (!logger.IsEnabled(LogLevel.Trace))
                return;
            try
            {
                var body = await GetBufferedHttpContentString(httpResponse.Content);
                logger.LogTrace($"{ApiName} Response body: {body}");
            }
            catch
            {
                //ignore stream reuse error
            }
        }

        protected void LogHeaders(HttpHeaders headers)
        {
            if (!logger.IsEnabled(LogLevel.Trace))
                return;
            if (headers.Count() == 0)
                return;
            logger.LogTrace("Headers:");
            foreach (var h in headers)
                foreach (var v in h.Value)
                    logger.LogTrace($"  {h.Key}:{v}");
        }

        protected async Task<string> GetBufferedHttpContentString(HttpContent content)
        {
            await content.LoadIntoBufferAsync();
            return await content.ReadAsStringAsync();
            //using var ms = new MemoryStream();
            //await content.CopyToAsync(ms, null, CancellationToken.None);
            //return Encoding.UTF8.GetString(ms.ToArray());
        }


        protected async Task<HttpResponseMessage> GetAsync(string url, object? args = null)
        {
            if (args != null)
            {
                if (!(args is Dictionary<string, string> dict))
                    dict = UrlQueryEncoder.ObjectToDictionary(args);
                url = UrlQueryEncoder.AddArgsToUrl(url, dict);
            }
            var req = new HttpRequestMessage(HttpMethod.Get, url);
            return await SendRequestAsync(req);
        }

        public static Dictionary<string, string> GetQueryDictionary(string query)
        {
            if (query.StartsWith("?"))
                query = query.Substring(1);
            if (String.IsNullOrWhiteSpace(query))
                return new Dictionary<string, string>();
            var parts = query.Split('&');
            return parts
                .Select(part => part.Split('=', 2))
                .GroupBy(pair => pair[0], pair => pair[1])
                .ToDictionary(g => g.Key, g => HttpUtility.UrlDecode(g.First())); //only first!                
        }

    }

}