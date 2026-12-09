namespace SkillDevelo.Common.Api
{
    internal class WebSockerTrace
    {
        private string apiName;
        private string v;
        private byte[] data;
        private object value;

        public WebSockerTrace(string apiName, string v, byte[] data, object value)
        {
            this.apiName = apiName;
            this.v = v;
            this.data = data;
            this.value = value;
        }
    }
}