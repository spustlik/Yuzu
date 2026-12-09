using Microsoft.Extensions.Logging;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace SkillDevelo.Common.Api
{
    /// <summary>
    /// websocket handlers should only read wss and do not do anything else
    /// if it is needed to send something to socket, it can be done by 
    /// public methods and webSocket field, which can be accessed from another thread
    /// </summary>
    public abstract class WebsocketHandler
    {
        public WebSocket Socket { get; protected set; } //can be null if client not initialized
        protected readonly ILogger logger;
        public IWebSocketTracer? Tracer { get;  }
        public string ApiName { get; protected set; }
        protected WebsocketHandler(ILogger logger, WebSocket socket, IWebSocketTracer? tracer)
        {
            ApiName = GetType().Name.Replace("Handler", "");
            this.Socket = socket;
            this.logger = logger;
            this.Tracer = tracer;
        }
        public static async Task<WebSocket> CreateClientSocket(Uri uri)
        {
            var ws = new ClientWebSocket();
            await ws.ConnectAsync(uri, CancellationToken.None);
            return ws;
        }
        protected async Task<WebSocketReceiveResult> ReadStream(Stream target, CancellationToken cancellation)
        {
            while (true)
            {
                var buffer = new byte[1024 * 4];
                var receiveResult = await Socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation);
                await target.WriteAsync(buffer, 0, receiveResult.Count);
                if (receiveResult.EndOfMessage || receiveResult.CloseStatus.HasValue)
                    return receiveResult;
            }
        }
        protected async Task SendStreamAsync(byte[] data, WebSocketMessageType messageType, CancellationToken cancellation)
        {
            await TraceSend(data, messageType);
            await Socket.SendAsync(data, messageType, endOfMessage: true, cancellation);
        }

        public async Task RunUntilClose(CancellationToken cancellation)
        {
            while (!cancellation.IsCancellationRequested && Socket.State == WebSocketState.Open)
            {
                using var ms = new MemoryStream();
                var request = await ReadStream(ms, cancellation);
                ms.Seek(0, SeekOrigin.Begin);
                await TraceRead(ms.ToArray(), request.MessageType);
                await Process(request, ms, cancellation);
            }
        }

        protected virtual async Task Process(WebSocketReceiveResult request, Stream data, CancellationToken cancellation)
        {
            logger.LogTrace($"WSS message {request.MessageType} received");
            switch (request.MessageType)
            {
                case WebSocketMessageType.Text:
                    var rd = new StreamReader(data);
                    var s = await rd.ReadToEndAsync(cancellation);
                    await ProcessText(request, s, cancellation);
                    break;
                case WebSocketMessageType.Binary:
                    await ProcessBinary(request, data, cancellation);
                    break;
                case WebSocketMessageType.Close:
                    logger.LogInformation($"WSS close received, ignoring");
                    //maybe only on client?
                    //logger.LogInformation($"WSS close received, closing websocket");
                    //await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None);
                    break;
                default:
                    return;
            }
        }

        private async Task TraceRead(byte[] data, WebSocketMessageType type)
        {
            if (Tracer == null) return;
            await Tracer.TraceWss(new WebSocketTrace(ApiName, "wss:" + type.ToString(), data, null));
        }
        private async Task TraceSend(byte[] data, WebSocketMessageType type)
        {
            if (Tracer == null) return;
            await Tracer.TraceWss(new WebSocketTrace(ApiName, "wss:" + type.ToString(), null, data));
        }


        protected virtual async Task ProcessBinary(WebSocketReceiveResult request, Stream binaryData, CancellationToken cancellation)
        {
        }

        protected virtual async Task ProcessText(WebSocketReceiveResult request, string text, CancellationToken cancellation)
        {
        }

        protected async Task SendJsonAsync<TD>(TD data, CancellationToken cancellation)
        {
            var json = JsonSerializer.Serialize(data);
            await SendStreamAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, cancellation);
        }

        protected async Task<byte[]> ReadBytes(Stream binaryData)
        {
            if (binaryData is MemoryStream ms)
            {
                return ms.ToArray();
            }
            using (var temp = new MemoryStream())
            {
                await binaryData.CopyToAsync(temp);
                return temp.ToArray();
            }
        }
    }
}