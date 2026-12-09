namespace SkillDevelo.Common.Api
{
    public record WebSocketTrace(string ApiName, string MessageType, byte[]? Request, byte[]? Response);
    public interface IWebSocketTracer
    {
        public Task TraceWss(WebSocketTrace trace);
    }
}