namespace SkillDevelo.Common.Api
{
    public interface IApiTracer
    {
        Task Trace(ApiTrace trace);
    }
    public record ApiTrace(
        Guid Id, 
        string ApiName,
        string Result,
        HttpRequestMessage Request, 
        HttpResponseMessage? Response);

}