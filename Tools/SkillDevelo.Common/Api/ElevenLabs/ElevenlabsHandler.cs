using Microsoft.Extensions.Logging;
using SkillDevelo.Common.Helpers;
using SkillDevelo.Common.PcmAudio;
using System.Reflection;

namespace SkillDevelo.Common.Api.ElevenLabs
{
    public class ElevenlabsHandler : WebsocketMessageHandler<WssMessageBase>
    {
        private readonly UrlQueryEncoder uriEncoder;
        private readonly ElevelabsProcessors processors;
        private static readonly string baseUrl = "wss://api.elevenlabs.io";
        public ElevenlabsHandler(
            ILoggerEx<ElevenlabsHandler> logger,
            UrlQueryEncoder uriEncoder,
            ElevelabsProcessors processors,
            IWebSocketTracer? tracer) : base(logger, socket: null!/*created later as client*/, tracer)
        {
            this.uriEncoder = uriEncoder;
            this.processors = processors;
        }

        public async Task CreateSocket(WssInitArgs options)
        {
            var args = uriEncoder.ObjectToDictionary(options);
            //options contains token and model
            var url = $"/v1/speech-to-text/realtime";
            url = uriEncoder.AddArgsToUrl(url, args);
            var uri = new Uri(new Uri(baseUrl), url);
            Socket = await CreateClientSocket(uri);
            logger.LogInformation($"Client socket created {Socket.State}");
        }

        #region KnownMessages

        protected override void InitKnownMessagesInCtor()
        {
            messageNamePropName = "message_type";
            messageDataPropName = "";
            var opt = new RouteBinderOptions
            {
                AllowPrivateMethods = true,
                RouteGetter = (mi) => GetRouteFromMethod(mi)
            };
            InitKnownMessagesFromMethods(this, opt);
            //errors have same struct but another type
            foreach (var err in Enum.GetValues<ScribeErrorType>())
            {
                AddKnownMessage(err.ToString(), typeof(WssEventScribeError),
                    (eventType, data, cancel) => ProcessError((WssEventScribeError)data, cancel));
            }
        }

        private string? GetRouteFromMethod(MethodInfo mi)
        {
            var args = mi.GetParameters();
            if (args.Length < 1 || !args[0].ParameterType.IsAssignableTo(typeof(WssMessageBase)))
                return null; //skip
            var mt = args[0].ParameterType;
            //get value of public const string type field
            var fi = mt.GetField(nameof(WssInputAudioChunk.type));
            if (fi == null) return null;
            var type = fi.GetValue(null) as string;
            return type;
        }
        #endregion
        public async Task SendAudio(PcmAudio16Se pcmAudio, bool commit, CancellationToken cancellation)
        {
            var req = new WssInputAudioChunk()
            {
                commit = commit,
                audio_base_64 = Convert.ToBase64String(pcmAudio.ToBytes()),
                sample_rate = pcmAudio.SampleRate,
            };
            await SendJsonAsync(req, cancellation);
        }
        #region redirect to handlers
        private Task Invoke<TM>(ProcessorMethod<TM>? handler, TM msg, CancellationToken cancellation)
        {
            if (handler != null)
                return handler(msg, cancellation);
            logger.LogInformation($"Processor of message {typeof(TM).Name} is not set");
            return Task.CompletedTask;
        }
        protected Task ProcessError(WssEventScribeError msg, CancellationToken cancellation) => Invoke(processors.ProcessError, msg, cancellation);
        protected Task ProcessWarning(WssEventScribeWarning msg, CancellationToken cancellation) => Invoke(this.processors.ProcessWarning, msg, cancellation);
        protected Task ProcessSessionStarted(WssEventSessionStarted msg, CancellationToken cancellation) => Invoke(processors.ProcessSessionStarted, msg, cancellation);
        protected Task ProcessPartialTranscript(WssEventPartialTranscript msg, CancellationToken cancellation) => Invoke(processors.ProcessPartialTranscript, msg, cancellation);
        protected Task ProcessCommitedTranscript(WssEventCommitedTranscript msg, CancellationToken cancellation) => Invoke(processors.ProcessCommitedTranscript, msg, cancellation);
        protected Task ProcessCommitedTranscriptWithTimestamps(WssEventCommitedTranscriptWithTimestamps msg, CancellationToken cancellation) => Invoke(processors.ProcessCommitedTranscriptWithTimestamps, msg, cancellation);
        protected Task ProcessEditedTranscript(WssEventEditedTranscript msg, CancellationToken cancellation) => Invoke(processors.ProcessEditedTranscript, msg, cancellation);
        protected Task ProcessCommittedTranscriptEntities(WssEventCommittedTranscriptEntities msg, CancellationToken cancellation) => Invoke(processors.ProcessCommittedTranscriptEntities, msg, cancellation);
        #endregion

    }

    public delegate Task ProcessorMethod<M>(M msg, CancellationToken cancellation);
    public class ElevelabsProcessors
    {
        public ProcessorMethod<WssEventScribeError>? ProcessError { get; set; }
        public ProcessorMethod<WssEventScribeWarning>? ProcessWarning { get; set; }
        public ProcessorMethod<WssEventSessionStarted>? ProcessSessionStarted { get; set; }
        public ProcessorMethod<WssEventPartialTranscript>? ProcessPartialTranscript { get; set; }
        public ProcessorMethod<WssEventCommitedTranscript>? ProcessCommitedTranscript { get; set; }
        public ProcessorMethod<WssEventCommitedTranscriptWithTimestamps>? ProcessCommitedTranscriptWithTimestamps { get; set; }
        public ProcessorMethod<WssEventEditedTranscript>? ProcessEditedTranscript { get; set; }
        public ProcessorMethod<WssEventCommittedTranscriptEntities>? ProcessCommittedTranscriptEntities { get; set; }

    }
}