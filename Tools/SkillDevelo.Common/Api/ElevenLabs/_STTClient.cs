using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SkillDevelo.Common.Api.ElevenLabs;
using SkillDriver.Api.Common;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace SkillDriver.Api.Repositories.ExternalAI.STT
{

    public class STTClient
    {
        private static int _MAXATTEMPS = 6;
        private ISTTProvider provider;
        private int? idUser { get; set; }
        private int guidInt { get; set; }
        private int? idusersimulation { get; set; }
        private int requestTryCount { get; set; }
        public STTClient(int? iduser = null)
        {
            this.provider = new STTElevenlabsRepostory();
            this.idUser = iduser;
            if (!this.idUser.HasValue && Thread.CurrentPrincipal is SdPrincipal user)
                this.idUser = user.Id;
        }

        public async Task<TranscriptionResponse> CallSTTApi(HttpClient httpClient, string[] urls, Models.AI_STTSettings settings, int? idusersimulation)
        {
            STTResponse res = null;
            this.requestTryCount = 1;
            this.guidInt = Guid.NewGuid().ToAbsHashCode();
            this.idusersimulation = idusersimulation;
            var isBackup = false;
            while (string.IsNullOrWhiteSpace(res?.Response?.Text) && requestTryCount <= _MAXATTEMPS)
            {
                try
                {
                    res = await provider.CallAPI(httpClient, urls, settings, isBackup, (request, requestedOn) => this.LogRequest(request, requestedOn));
                    if (res?.Response != null && string.IsNullOrWhiteSpace(res.Response.Text))
                        throw new AIEmptyResponseException("Empty response");
                }
                catch (Exception ex)
                {
                    if (ex is AIException<STTResponse> aiException)
                        res = aiException.LogData;
                    else
                    {
                        if (res == null)
                        {
                            res = new STTResponse();
                        }
                        res.Error = JObject.FromObject(ex);
                    }
                    await LogResponse(res);


                    if (ex is AIInvalidContentException<STTResponse>)
                        return new TranscriptionResponse();

                    if (ex is AIInvalidApiKey11labsException<STTResponse>)
                        isBackup = true;
                    guidInt = Guid.NewGuid().ToAbsHashCode();
                    requestTryCount++;

                    if (requestTryCount < _MAXATTEMPS)
                    {
                        if (requestTryCount <= 2)
                            await Task.Delay(1500);
                        else if (requestTryCount >= 3)
                        {
                            if (ex is AIEmptyResponseException)
                                return res.Response;

                            var r = new Random(DateTime.Now.Millisecond);
                            await Task.Delay(r.Next(1500, 30000));
                        }
                    }
                    else throw;
                }
            }
            await LogResponse(res);
            res.Response.GuidInt = guidInt;
            res.Response.IdUser = idUser;
            return res.Response;
        }

        private async Task LogRequest(JObject logRequest, DateTime requstedOn)
        {
            if (logRequest is null)
                return;
            var logs = new List<TraceData>();
            logRequest["guid"] = this.guidInt;
            logs.Add(new TraceData
            {
                CreatedOn = requstedOn,
                Data = logRequest,
                IdUser = this.idUser,
                Module = TraceRepo.AI_STT,
                ParaInt = this.guidInt,
                Msg = $"Request #{this.requestTryCount}",
                ParamText = provider.GetType().Name,
                Type = "T"
            });

            await TraceRepo.AlwaysTraceAsync(logs, this.idusersimulation);
        }
        private async Task LogResponse(STTResponse response)
        {
            var logs = new List<TraceData>();

            var isError = response.Error != null;
            JObject resObj = isError ? response.Error : JObject.FromObject(response.Response);
            //if (resObj.ContainsKey(nameof(TranscriptionResponse.Words).ToLower()))
            //    resObj.Remove(nameof(TranscriptionResponse.Words).ToLower());
            resObj["guid"] = guidInt;
            logs.Add(new TraceData
            {
                CreatedOn = DateTime.Now,
                Data = resObj,
                IdUser = this.idUser,
                Module = TraceRepo.AI_STT,
                ParaInt = guidInt,
                Msg = isError ? $"Error #{requestTryCount}" : $"Response #{requestTryCount}",
                ParamText = provider.GetType().Name,
                Type = isError ? "E" : "T"
            });

            await TraceRepo.AlwaysTraceAsync(logs, idusersimulation);
        }
    }

    public class STTResponse
    {
        public TranscriptionResponse Response { get; set; }
        public JObject Error { get; set; }
    }

    public class TranscriptionResponse
    {

        [JsonProperty("language_code")]
        public string LanguageCode { get; set; }
        [JsonProperty("language_probability")]
        public double LanguageProbability { get; set; }
        [JsonProperty("text")]
        public string Text { get; set; }
        [JsonProperty("words")]
        public List<Word> Words { get; set; }
        [JsonIgnore]
        public int? IdUser { get; set; }
        [JsonIgnore]
        public int GuidInt { get; set; }
    }

    public class Word
    {
        [JsonProperty("text")]
        public string Text { get; set; }
        [JsonProperty("type")]
        public string Type { get; set; }
        [JsonProperty("speaker_id")]
        public string SpeakerId { get; set; }
    }
}