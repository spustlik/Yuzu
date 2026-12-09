using Microsoft.Extensions.Logging;
using SkillDevelo.Common.Helpers;
using System.Net.WebSockets;
using System.Text.Json;

namespace SkillDevelo.Common.Api
{
    public abstract class WebsocketMessageHandler<TM> : WebsocketHandler
    {
        protected string messageNamePropName = "event";
        protected string messageDataPropName = "data"; //can be null to use whole object
        protected WebsocketMessageHandler(ILogger logger, WebSocket socket, IWebSocketTracer? tracer) : base(logger, socket, tracer)
        {
            InitKnownMessagesInCtor();
        }

        protected abstract void InitKnownMessagesInCtor();
        protected void InitKnownMessagesFromMethods<TC>(TC instance, RouteBinderOptions? options = null) where TC : class
        {
            var rb = new RouteBinder<MessageHandler>();
            var routes = rb.GetRoutes(instance, options);
            foreach (var route in routes)
            {
                var handler = route.Invoker.With(instance);
                AddKnownMessage(route.Route, route.Method.GetParameters().First().ParameterType, handler);
            }
        }

        public delegate object MessageHandler(string messageName, TM data, CancellationToken cancellation);
        public record WssMessageInfo(string MessageName, Type MessageType, MessageHandler Handler);
        protected Dictionary<string, WssMessageInfo> knownMessages = new();
        public IEnumerable<WssMessageInfo> KnownMessages => knownMessages.Values;

        protected void AddKnownMessage(string messageName, Type messageType, MessageHandler handler)
        {
            var h = new WssMessageInfo(messageName, messageType, handler);
            knownMessages.Add(h.MessageName, h);
        }
        protected override async Task ProcessText(WebSocketReceiveResult request, string text, CancellationToken cancellation)
        {
            logger.LogInformation($"Text data received {text.Length}");
            await ProcessTextData(text, cancellation);
        }
        //public to allow testing
        public async Task<bool> ProcessTextData(string text, CancellationToken cancellation)
        {
            if (!ParsePayload(text, out var messageName, out var cfg, out var dataElement))
                return false;
            try
            {
                var messageData = dataElement.Deserialize(cfg.MessageType);
                if (messageData is not TM ev)
                {
                    logger.LogError($"Payload '{messageDataPropName}' cannot be deserialized to {cfg.MessageType}");
                    return false;
                }
                var r = cfg.Handler(messageName, ev, cancellation);
                if (r is Task resultTask)
                    await resultTask;
                return true;
            }
            catch (Exception e)
            {
                logger.LogError(e, $"Processing message {messageName}");
                return false;
            }            
        }

        private bool ParsePayload(string text, out string messageName, out WssMessageInfo cfg, out JsonElement dataElement)
        {
            messageName = null!;
            cfg = null!;
            dataElement = default;
            var payload = JsonDocument.Parse(text);
            if (payload == null)
            {
                logger.LogError($"Payload should be JSON");
                return false;
            }
            if (!payload.RootElement.TryGetProperty(messageNamePropName, out var messageNameProp))
            {
                logger.LogError($"Payload should contain '${messageNamePropName}'");
                return false;
            }
            messageName = messageNameProp.GetString()!;
            if (string.IsNullOrEmpty(messageName))
            {
                logger.LogError($"Payload '${messageNamePropName}' is empty");
                return false;
            }
            if (!knownMessages.TryGetValue(messageName, out cfg))
            {
                logger.LogError($"Cannot find message with name '{messageName}'");
                return false;
            }
            if (string.IsNullOrEmpty(messageDataPropName))
            {
                if (payload.RootElement.ValueKind != JsonValueKind.Object)
                {
                    logger.LogError($"Payload should be object");
                    return false;
                }
                dataElement = payload.RootElement;
                return true;
            }
            if (!payload.RootElement.TryGetProperty(messageDataPropName, out dataElement))
            {
                logger.LogError($"Payload should contain '{messageDataPropName}'");
                return false;
            }
            if (dataElement.ValueKind != JsonValueKind.Object)
            {
                logger.LogError($"Payload '{messageDataPropName}' should be object");
                return false;
            }
            return true;
        }
    }
}