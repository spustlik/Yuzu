namespace SkillDevelo.Common.Api
{
    public class ApiException : Exception
    {
        public string ApiName { get; }
        public object? ErrorMessage { get; set; }

        public ApiException(string apiName, string? message = null, Exception? innerException = null) : base(message, innerException) => ApiName = apiName;
    }

    public class ApiException<TE> : ApiException
    {
        public new TE ErrorMessage
        {
            get { return (TE)base.ErrorMessage!; }
            set { base.ErrorMessage = value; }
        }
        public ApiException(string apiName, string? message = null, Exception? innerException = null) : base(apiName, message, innerException)
        {
        }
    }
}