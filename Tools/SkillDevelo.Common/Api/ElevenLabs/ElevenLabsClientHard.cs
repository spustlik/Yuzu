using Microsoft.Extensions.Logging;
using SkillDevelo.Common.PcmAudio;
using System.Text.Encodings.Web;

namespace SkillDevelo.Common.Api.ElevenLabs
{
    public class ElevenLabsClientHard
    {
        private readonly ILoggerEx<ElevenLabsClientHard> logger;
        private readonly string apiKey;
        private readonly string apiKey2;

        public ElevenLabsClientHard(ILoggerEx<ElevenLabsClientHard> loggerEx, string apiKey, string apiKey2)
        {
            this.logger = loggerEx;
            this.apiKey = apiKey;
            this.apiKey2 = apiKey2;
        }
        public async Task<ElevenLabsClient.SuToken> CreateSingleUseToken()
        {
            var cli = new ElevenLabsClient(logger.CreateLoggerEx<ElevenLabsClient>(), apiKey);
            try
            {
                var result = await cli.CreateSingleUseToken();
                logger.LogInformation($"Token acquired");
                return result;
            }
            catch (ApiException<ResponseError> apiErr)
            {
                var isSvcUnavailable = apiErr.ErrorMessage?.Error?.Contains(ResponseError.SERVICE_UNAVAILABLE_ERROR) == true;
                if (isSvcUnavailable)
                    await Task.Delay(1000);
                var isInvalidApiKey = apiErr.ErrorMessage?.Error?.Contains(ResponseError.INVALID_API_KEY_ERROR) == true;
                if (!isSvcUnavailable && !isInvalidApiKey)
                    throw;
                logger.LogWarning($"Trying second api key");
                cli = new ElevenLabsClient(logger.CreateLoggerEx<ElevenLabsClient>(), apiKey2);
                var result = await cli.CreateSingleUseToken();
                logger.LogInformation($"Token acquired from backup key");
                return result;
            }
        }

        private WssInitArgs initOptions;
        private ElevenlabsHandler handler;
        public async Task CreateHandler(ElevelabsProcessors processors, IWebSocketTracer? tracer, WssInitArgs initOptions)
        {
            logger.LogInformation($"Creating handler");
            //get urlEncoder setting from api
            var urlEncoder = new ElevenLabsClient(logger.CreateLoggerEx<ElevenLabsClient>(), apiKey).UrlQueryEncoder;
            handler = new ElevenlabsHandler(logger.CreateLoggerEx<ElevenlabsHandler>(), urlEncoder, processors, tracer);
            this.initOptions = initOptions;
        }
        /// <summary>
        /// runs wss handler to 11labs endpoint and stops only on stopToken
        /// if you want to stop from handler, you must use cencellationTokenSource 
        /// and call cancel
        /// WARNING: if you want to send something, this must be called first
        /// but not so much early, because 11labs is closing socket afer while of inactivity
        /// </summary>
        public async Task HandleWebSocketsToStop(CancellationToken stopToken)
        {
            logger.LogInformation($"HandleWebSocketsToStop");
            bool force = false;
            while (!stopToken.IsCancellationRequested)
            {
                await EnsureSocket(force);
                await handler.RunUntilClose(stopToken);
                if (handler.Socket.CloseStatus == System.Net.WebSockets.WebSocketCloseStatus.NormalClosure)
                {
                    logger.LogInformation($"handler closed socket, exiting");
                    return;
                }
                logger.LogInformation($"handler ended state={handler.Socket.State}, closeStatus=${handler.Socket.CloseStatus} {handler.Socket.CloseStatusDescription}, cycling");
                force = true;
            }
        }

        private ManualResetEventSlim _socketIsFree = new(true);
        private async Task EnsureSocket(bool force = false)
        {
            _socketIsFree.Wait();
            if (!force && handler.Socket != null)
                return;
            _socketIsFree.Reset();
            try
            {
                logger.LogInformation($"Creating handler socket {(force ? "(force)" : "")}");
                if (initOptions.token != null)
                {
                    try
                    {
                        //try to reuse token
                        await handler.CreateSocket(initOptions);
                        logger.LogInformation($"token reused");
                    }
                    catch { }
                }
                var token = await CreateSingleUseToken();
                initOptions.token = token.token;
                await handler.CreateSocket(initOptions);
            }
            finally
            {
                _socketIsFree.Set();
            }
        }

        public async Task SendAudio(PcmAudio16Se pcm, bool commit, CancellationToken stopToken)
        {
            await EnsureSocket();
            logger.LogInformation($"Sending audio");
            await handler.SendAudio(pcm, commit, stopToken);
        }
    }
}