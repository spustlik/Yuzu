using SkillDriver.Api.Repositories.ExternalAI.STT;
using System.Text;
using System.Text.RegularExpressions;

namespace SkillDevelo.Common.Api.ElevenLabs
{
    public sealed class ElevenlabsAPI
    {
        public static string ELEVENLABSID = "elevenlabs_";
        public const string INVALID_API_KEY_ERROR = "invalid api key";
        public const string SERVICE_UNAVAILABLE_ERROR = "service_unavailable";

        // Mirrored on the client by SERVER_TTS_* in SkillDriver.Web/app/components/speechApi.ts - the
        // browser's TTS request timeout is derived from this (non-streaming) ladder, so change the two together.
        // 1 original attempt + 3 retries
        private const int TTS_MAX_ATTEMPTS = 4;
        // First retry waits this long, then the delay doubles each time (3s -> 6s -> 12s, ~20s total)
        private const int TTS_INITIAL_RETRY_DELAY_MS = 3000;
        // Streaming retries use short delays to keep live audio responsive (250ms -> 500ms -> 1000ms)
        private const int TTS_STREAM_INITIAL_RETRY_DELAY_MS = 250;

        // 1 second of PCM 24kHz 16-bit = 48000 bytes
        private const int TARGET_CHUNK_SIZE = 48000;
        public static string GetToken(bool backup)
        {
            var keys = AppDBConfiguration.ElevenlabsKeys;
            if (!backup)
                return keys[0];
            else
                return keys[1];
        }

        private static bool IsServiceUnavailable(string response) =>
            response != null && response.Contains(SERVICE_UNAVAILABLE_ERROR);

        class SpeechToken
        {

        }
        class TraceData { 
        }
        public async Task<SpeechToken> GetTokenSTT(bool isBackup = false)
        {
            var logs = new List<TraceData>();
            var url = $"https://api.elevenlabs.io/v1/single-use-token/realtime_scribe";
            HttpClient client = new HttpClient();
            client.DefaultRequestHeaders.Add("xi-api-key", ElevenlabsAPI.GetToken(isBackup));
            string response = string.Empty;
            STTToken  token;

            var guid = Guid.NewGuid().ToAbsHashCode();
            TraceRepo.LogData(logs, null, $"Request {url}", TraceRepo.AI_STT, nameof(ElevenlabsAPI), LogType.Trace, guid);

            try
            {
                using (HttpResponseMessage httpResp = await client.PostAsync(url, null).ConfigureAwait(false))
                {
                    if (!httpResp.IsSuccessStatusCode)
                    {
                        response = await httpResp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        httpResp.EnsureSuccessStatusCode();
                    }
                    token = await httpResp.Content.ReadAsAsync<STTToken>().ConfigureAwait(false);
                    TraceRepo.LogData(logs, JObject.FromObject(token), $"Response {url}", TraceRepo.AI_STT, nameof(ElevenlabsAPI), LogType.Trace, guid);
                }
                await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                var jErr = JObject.FromObject(ex);
                jErr["elevenlabsError"] = response;
                TraceRepo.LogData(logs, jErr, $"Response Error {url}", TraceRepo.AI_STT, nameof(ElevenlabsAPI), LogType.Error, guid);
                await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                if (AIInvalidApiKey11labsException<Object>.IsInvalidApiKeyException(response))
                    return await GetTokenSTT(true).ConfigureAwait(false);
                else if (IsServiceUnavailable(response) && !isBackup)
                {
                    await Task.Delay(1000).ConfigureAwait(false);
                    return await GetTokenSTT(true).ConfigureAwait(false);
                }
                else
                    throw;
            }

            return new SpeechToken { Token = token.Token, Expires = DateTime.Now.AddMinutes(14)};
        }

        public async Task<TTSResponse> TTS(string voice, ElevenLabsTTSRequest request, bool isBackup, bool isMp3, int? idusersimulation, int? iduser)
        {
            if (request == null)
                return null;

            int retryDelayMs = TTS_INITIAL_RETRY_DELAY_MS;

            for (int attempt = 1; ; attempt++)
            {
                var logs = new List<TraceData>();
                byte[] result = null;
                string exp = string.Empty;
                string requestId = null;
                var token = GetToken(isBackup);

                var url = $"https://api.elevenlabs.io/v1/text-to-speech/{voice}";
                if (!isMp3)
                    url += "?output_format=pcm_24000";

                var guid = Guid.NewGuid().ToAbsHashCode();
                var jObj = JObject.FromObject(request);
                TraceRepo.LogData(logs, jObj, $"Request {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid, iduser);
                try
                {
                    using (var client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.Add("xi-api-key", token);
                        if (isMp3)
                            client.DefaultRequestHeaders.Add("accept", "audio/mpeg");
                        else
                            client.DefaultRequestHeaders.Add("accept", "audio/pcm;rate=24000");

                        var content = new StringContent(jObj.ToString(), Encoding.UTF8, "application/json");
                        var resp = await client.PostAsync(url, content).ConfigureAwait(false);
                        if (!resp.IsSuccessStatusCode)
                        {
                            exp = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                            resp.EnsureSuccessStatusCode();
                        }
                        result = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        var jobj = new JObject();
                        jobj["Length"] = result.Length;
                        TraceRepo.LogData(logs, jobj, $"Response {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid, iduser);
                        requestId = resp.Headers.GetValues("request-id").FirstOrDefault();
                    }
                    await TraceRepo.AlwaysTraceAsync(logs, idusersimulation).ConfigureAwait(false);

                    return new TTSResponse
                    {
                        Audio = result,
                        RequestId = requestId,
                    };
                }
                catch (Exception ex)
                {
                    bool isLastAttempt = attempt >= TTS_MAX_ATTEMPTS;

                    var jErr = JObject.FromObject(ex);
                    jErr["elevenlabsError"] = exp;
                    jErr["attempt"] = attempt;
                    jErr["isBackup"] = isBackup;
                    // Intermediate failures are logged as Warning, only the final one as Error.
                    TraceRepo.LogData(logs, jErr, $"Response Error {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), isLastAttempt ? LogType.Error : LogType.Warning, guid, iduser);
                    await TraceRepo.AlwaysTraceAsync(logs, idusersimulation).ConfigureAwait(false);

                    if (isLastAttempt)
                        throw;

                    await Task.Delay(retryDelayMs).ConfigureAwait(false);
                    retryDelayMs *= 2;    // 3s -> 6s -> 12s
                    isBackup = !isBackup; // alternate primary/backup key on each retry
                }
            }
        }

        public async Task<TTSResponse> TTSStream(string voice, ElevenLabsTTSRequest request, bool isBackup, int? idusersimulation, int? iduser, Action<byte[]> onChunk, CancellationToken token)
        {
            if (request == null)
                return null;

            int retryDelayMs = TTS_STREAM_INITIAL_RETRY_DELAY_MS;

            for (int attempt = 1; ; attempt++)
            {
                var logs = new List<TraceDataTokens>();
                string exp = string.Empty;
                string requestId = null;

                var apiKey = GetToken(isBackup);
                var url = $"https://api.elevenlabs.io/v1/text-to-speech/{voice}/stream?output_format=pcm_24000";

                var guid = Guid.NewGuid().ToAbsHashCode();
                var jObj = JObject.FromObject(request);

                TraceRepo.LogData(logs, jObj, $"Request {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid, 0, null, iduser);

                int totalBytes = 0;
                // Tracks whether any audio was already pushed downstream this attempt - once it has,
                // a retry would duplicate audio in the consumer, so we must not retry anymore.
                bool chunksEmitted = false;
                try
                {
                    using (var cts = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        cts.CancelAfter(TimeSpan.FromSeconds(15));

                        var content = new StringContent(jObj.ToString(), Encoding.UTF8, "application/json");

                        var requestMessage = new HttpRequestMessage(HttpMethod.Post, url);

                        requestMessage.Headers.Add("xi-api-key", apiKey);
                        requestMessage.Content = content;
                        using (var resp = await _httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                        {
                            if (!resp.IsSuccessStatusCode)
                            {
                                exp = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                                resp.EnsureSuccessStatusCode();
                            }

                            requestId = resp.Headers.TryGetValues("request-id", out var values) ? values.FirstOrDefault() : null;

                            using (var stream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                            {
                                var accumulator = new List<byte>();
                                var buffer = new byte[16384];
                                int bytesRead;

                                while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false)) > 0)
                                {
                                    totalBytes += bytesRead;
                                    accumulator.AddRange(new ArraySegment<byte>(buffer, 0, bytesRead));

                                    // Send only when enough data is accumulated (and always an even number of bytes)
                                    while (accumulator.Count >= TARGET_CHUNK_SIZE)
                                    {
                                        var chunk = accumulator.GetRange(0, TARGET_CHUNK_SIZE).ToArray();
                                        accumulator.RemoveRange(0, TARGET_CHUNK_SIZE);
                                        chunksEmitted = true;
                                        onChunk?.Invoke(chunk);
                                    }
                                }

                                // Remainder - align to an even number of bytes
                                if (accumulator.Count > 0)
                                {
                                    if (accumulator.Count % 2 != 0)
                                        accumulator.Add(0); // padding
                                    chunksEmitted = true;
                                    onChunk?.Invoke(accumulator.ToArray());
                                }
                            }
                        }
                    }
                    var jobj = new JObject();
                    jobj["Length"] = totalBytes;
                    TraceRepo.LogData(logs, jobj, $"Response {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid, request.Text.Length, "speechApi-elevenlabs - TTS", iduser);
                    await TraceRepo.AlwaysTraceAsync(logs, idusersimulation).ConfigureAwait(false);

                    return new TTSResponse
                    {
                        Audio = null, // protože streamujeme
                        RequestId = requestId
                    };
                }
                catch (Exception ex)
                {
                    // The caller asked to cancel - propagate without retrying.
                    if (token.IsCancellationRequested)
                        throw;

                    // We can only retry while nothing has been streamed downstream yet; once chunks
                    // were emitted a retry would duplicate audio, so this becomes a terminal failure.
                    bool isLastAttempt = attempt >= TTS_MAX_ATTEMPTS;
                    bool giveUp = isLastAttempt || chunksEmitted;

                    var jErr = JObject.FromObject(ex);
                    jErr["elevenlabsError"] = exp;
                    jErr["attempt"] = attempt;
                    jErr["isBackup"] = isBackup;
                    // Intermediate failures are logged as Warning, only the final one as Error.
                    TraceRepo.LogData(logs, jErr, $"Response Error {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), giveUp ? LogType.Error : LogType.Warning, guid, request.Text.Length, "speechApi-elevenlabs - TTS", iduser);
                    await TraceRepo.AlwaysTraceAsync(logs, idusersimulation).ConfigureAwait(false);

                    if (giveUp)
                        throw;

                    await Task.Delay(retryDelayMs, token).ConfigureAwait(false);
                    retryDelayMs *= 2;    // 250ms -> 500ms -> 1000ms
                    isBackup = !isBackup; // alternate primary/backup key on each retry
                }
            }
        }

        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
        private const string STT_URL = "https://api.elevenlabs.io/v1/speech-to-text";
        /// <summary>
        /// The HttpClient is shared by the parallel transcriptions of one recording (SimulationTranscriber),
        /// so the API key travels on each request and DefaultRequestHeaders are never touched. Adding to them
        /// from concurrent calls corrupts the header dictionary on .NET Framework: the call already sending
        /// fails with ArgumentNullException in Monitor.Enter, and every later header lookup on that client
        /// loops forever - the transcription never finishes and nothing more reaches apptrace.
        /// <paramref name="beforeSend"/> runs once the request is fully built, right before the upload.
        /// </summary>
        public async Task<STTResponse> STT(HttpClient httpClient, AI_STTSettings settings, JObject jRequest, bool isBackup, Stream audio, Func<Task> beforeSend = null)
        {
            var result = new STTResponse();
            if (settings == null)
                return result;

            bool ownsHttpClient = httpClient == null;
            if (ownsHttpClient)
                httpClient = new HttpClient();
            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Post, STT_URL))
                {
                    request.Headers.Add("xi-api-key", GetToken(isBackup));
                    var form = new MultipartFormDataContent();
                    request.Content = form;

                    var streamContent = new StreamContent(audio);
                    streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/mpeg");
                    form.Add(streamContent, "file", "file.mp3");

                    FillRequest(jRequest, form, "model_id", settings.Model);
                    if (settings.SpeakersCount > 1)
                        FillRequest(jRequest, form, "num_speakers", settings.SpeakersCount);

                    FillRequest(jRequest, form, "language_code", settings.Language);
                    FillRequest(jRequest, form, "timestamps_granularity", "none");
                    FillRequest(jRequest, form, "diarize", settings.IsDiarize);
                    fillBiasedKeywords(jRequest, form, settings.Prompt);
                    FillRequest(jRequest, form, "tag_audio_events", settings.IsTagAudioEvents);

                    if (beforeSend != null)
                        await beforeSend().ConfigureAwait(false);

                    using (var response = await httpClient.SendAsync(request).ConfigureAwait(false))
                    {
                        var resultString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!response.IsSuccessStatusCode)
                        {
                            var message = "Error STT";
                            var jerror = JObject.Parse(resultString);
                            var err = jerror["detail"];
                            if (err != null)
                            {
                                message += $" - {err["status"]} - {err["message"]}";
                            }
                            result.Error = jerror;
                            if (AIInvalidApiKey11labsException<STTResponse>.IsInvalidApiKeyException(message))
                                throw new AIInvalidApiKey11labsException<STTResponse>(message, result);
                            if (AIInvalidContentException<STTResponse>.IsAIInvalidContentException(message))
                                throw new AIInvalidContentException<STTResponse>(message, result);
                            throw new AIException<STTResponse>(message, result);
                        }

                        result.Response = JsonConvert.DeserializeObject<TranscriptionResponse>(resultString);
                    }
                }
            }
            finally
            {
                if (ownsHttpClient)
                    httpClient.Dispose();
            }

            if (!settings.IsDiarize)
                result.Response.Words = new List<Word>();
            return result;
        }

        private void fillBiasedKeywords(JObject logRequst, MultipartFormDataContent form, string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                return;
            var spliterator = prompt.Contains(",") ? ',' : ';';
            var jArray = new JArray();
            foreach (var item in prompt.Split(spliterator))
            {
                jArray.Add(new JValue(new Regex("\"").Replace(item, "")));
            }
            var jArrayString = jArray.ToString();
            form.Add(new StringContent(jArrayString), "biased_keywords[]");
            logRequst["biased_keywords"] = jArray;
        }

        private static void FillRequest(JObject logRequst, MultipartFormDataContent form, string element, object value)
        {
            form.Add(new StringContent(value.ToString()), element);
            logRequst[element] = new JValue(value);
        }

        // Creates a pronunciation dictionary from a PLS lexicon file.
        // POST https://api.elevenlabs.io/v1/pronunciation-dictionaries/add-from-file
        public async Task<PronunciationDictionaryResponse> CreatePronunciationDictionaryFromFile(string name, string plsXml, string description = null, bool isBackup = false)
        {
            var logs = new List<TraceData>();
            var url = "https://api.elevenlabs.io/v1/pronunciation-dictionaries/add-from-file";
            string response = string.Empty;
            var guid = Guid.NewGuid().ToAbsHashCode();
            PronunciationDictionaryResponse result;

            using (var client = new HttpClient())
            using (var form = new MultipartFormDataContent())
            {
                client.DefaultRequestHeaders.Add("xi-api-key", GetToken(isBackup));

                form.Add(new StringContent(name), "name");
                if (!string.IsNullOrWhiteSpace(description))
                    form.Add(new StringContent(description), "description");

                var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(plsXml ?? string.Empty));
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/xml");
                form.Add(fileContent, "file", "dictionary.pls");

                var jReq = new JObject();
                jReq["name"] = name;
                jReq["rulesFileLength"] = plsXml?.Length ?? 0;
                TraceRepo.LogData(logs, jReq, $"Request {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid);

                try
                {
                    using (var httpResp = await client.PostAsync(url, form).ConfigureAwait(false))
                    {
                        response = await httpResp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        httpResp.EnsureSuccessStatusCode();
                    }

                    var jResp = JObject.Parse(response);
                    TraceRepo.LogData(logs, jResp, $"Response {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid);
                    await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                    result = new PronunciationDictionaryResponse
                    {
                        Id = (string)jResp["id"],
                        VersionId = (string)jResp["version_id"],
                        Name = (string)jResp["name"],
                        VersionRulesNum = (int?)jResp["version_rules_num"] ?? 0
                    };
                }
                catch (Exception ex)
                {
                    var jErr = JObject.FromObject(ex);
                    jErr["elevenlabsError"] = response;
                    TraceRepo.LogData(logs, jErr, $"Response Error {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Error, guid);
                    await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                    // retry once with the backup key on an invalid-key error
                    if (!isBackup && AIInvalidApiKey11labsException<object>.IsInvalidApiKeyException(response))
                        return await CreatePronunciationDictionaryFromFile(name, plsXml, description, true).ConfigureAwait(false);
                    throw;
                }
            }

            return result;
        }

        // Adds (upserts) alias rules to an EXISTING dictionary - keeps the same dictionary id,
        // returns a new version. POST .../{dictId}/add-rules
        public async Task<PronunciationDictionaryResponse> AddPronunciationRules(string dictId, IEnumerable<(string grapheme, string alias)> rules, bool isBackup = false)
        {
            var jRules = new JArray();
            foreach (var r in rules)
            {
                if (string.IsNullOrWhiteSpace(r.grapheme) || string.IsNullOrWhiteSpace(r.alias))
                    continue;
                var jr = new JObject();
                jr["string_to_replace"] = r.grapheme;
                jr["type"] = "alias";
                jr["alias"] = r.alias;
                jRules.Add(jr);
            }
            var body = new JObject();
            body["rules"] = jRules;
            return await PostPronunciationRulesChange(
                $"https://api.elevenlabs.io/v1/pronunciation-dictionaries/{dictId}/add-rules",
                body, isBackup, () => AddPronunciationRules(dictId, rules, true)).ConfigureAwait(false);
        }

        // Removes rules (by grapheme / string_to_replace) from an EXISTING dictionary - keeps the
        // same dictionary id, returns a new version. POST .../{dictId}/remove-rules
        public async Task<PronunciationDictionaryResponse> RemovePronunciationRules(string dictId, IEnumerable<string> ruleStrings, bool isBackup = false)
        {
            var jStrings = new JArray();
            foreach (var s in ruleStrings)
            {
                if (!string.IsNullOrWhiteSpace(s))
                    jStrings.Add(s);
            }
            var body = new JObject();
            body["rule_strings"] = jStrings;
            return await PostPronunciationRulesChange(
                $"https://api.elevenlabs.io/v1/pronunciation-dictionaries/{dictId}/remove-rules",
                body, isBackup, () => RemovePronunciationRules(dictId, ruleStrings, true)).ConfigureAwait(false);
        }

        private async Task<PronunciationDictionaryResponse> PostPronunciationRulesChange(string url, JObject body, bool isBackup, Func<Task<PronunciationDictionaryResponse>> retryWithBackup)
        {
            var logs = new List<TraceData>();
            string response = string.Empty;
            var guid = Guid.NewGuid().ToAbsHashCode();
            PronunciationDictionaryResponse result;

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("xi-api-key", GetToken(isBackup));
                TraceRepo.LogData(logs, body, $"Request {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid);

                try
                {
                    var content = new StringContent(body.ToString(), Encoding.UTF8, "application/json");
                    using (var httpResp = await client.PostAsync(url, content).ConfigureAwait(false))
                    {
                        response = await httpResp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        httpResp.EnsureSuccessStatusCode();
                    }

                    var jResp = JObject.Parse(response);
                    TraceRepo.LogData(logs, jResp, $"Response {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid);
                    await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                    result = new PronunciationDictionaryResponse
                    {
                        Id = (string)jResp["id"],
                        VersionId = (string)jResp["version_id"],
                        Name = (string)jResp["name"],
                        VersionRulesNum = (int?)jResp["version_rules_num"] ?? 0
                    };
                }
                catch (Exception ex)
                {
                    var jErr = JObject.FromObject(ex);
                    jErr["elevenlabsError"] = response;
                    TraceRepo.LogData(logs, jErr, $"Response Error {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Error, guid);
                    await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                    if (!isBackup && AIInvalidApiKey11labsException<object>.IsInvalidApiKeyException(response))
                        return await retryWithBackup().ConfigureAwait(false);
                    throw;
                }
            }

            return result;
        }

        // Reads the latest version id + full rules (grapheme + alias) of an EXISTING dictionary.
        // GET .../{dictId}
        public async Task<(string LatestVersionId, List<(string grapheme, string alias)> Rules)> GetPronunciationDictionary(string dictId, bool isBackup = false)
        {
            var logs = new List<TraceData>();
            var url = $"https://api.elevenlabs.io/v1/pronunciation-dictionaries/{dictId}";
            string response = string.Empty;
            var guid = Guid.NewGuid().ToAbsHashCode();

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("xi-api-key", GetToken(isBackup));
                TraceRepo.LogData(logs, null, $"Request {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid);

                try
                {
                    using (var httpResp = await client.GetAsync(url).ConfigureAwait(false))
                    {
                        response = await httpResp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        httpResp.EnsureSuccessStatusCode();
                    }

                    var jResp = JObject.Parse(response);
                    TraceRepo.LogData(logs, jResp, $"Response {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Trace, guid);
                    await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                    var latestVersionId = (string)jResp["latest_version_id"];
                    var rules = new List<(string grapheme, string alias)>();
                    if (jResp["rules"] is JArray rulesArr)
                    {
                        foreach (var rule in rulesArr)
                        {
                            var s = (string)rule["string_to_replace"];
                            if (!string.IsNullOrEmpty(s))
                                rules.Add((s, (string)rule["alias"]));
                        }
                    }
                    return (latestVersionId, rules);
                }
                catch (Exception ex)
                {
                    var jErr = JObject.FromObject(ex);
                    jErr["elevenlabsError"] = response;
                    TraceRepo.LogData(logs, jErr, $"Response Error {url}", TraceRepo.AI_TTS, nameof(ElevenlabsAPI), LogType.Error, guid);
                    await TraceRepo.AlwaysTraceAsync(logs, null).ConfigureAwait(false);

                    if (!isBackup && AIInvalidApiKey11labsException<object>.IsInvalidApiKeyException(response))
                        return await GetPronunciationDictionary(dictId, true).ConfigureAwait(false);
                    throw;
                }
            }
        }

        // Convenience: just the rule "string_to_replace" values (used by publish to compute removals).
        public async Task<(string LatestVersionId, List<string> RuleStrings)> GetPronunciationDictionaryRuleStrings(string dictId, bool isBackup = false)
        {
            var dict = await GetPronunciationDictionary(dictId, isBackup).ConfigureAwait(false);
            return (dict.LatestVersionId, dict.Rules.Select(r => r.grapheme).ToList());
        }

    }
   public class AIInvalidApiKey11labsException<T> : AIException<T>
    {
        public static bool IsInvalidApiKeyException(string message) => message.ToLower().Contains(ElevenlabsAPI.INVALID_API_KEY_ERROR);
        public AIInvalidApiKey11labsException(string msg, T jObj)
            : base(msg, jObj)
        {

        }
    }

}