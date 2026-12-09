using System.Collections.Specialized;
using System.Text;

namespace SkillDevelo.Common.Api
{
    public class HttpRequestWrap
    {
        private readonly Func<Task<byte[]>> getContentAsync;

        public string Authorization { get; }
        public string MediaType { get; set; }
        public long ContentLength { get; }
        public Encoding ContentEncoding { get; }
        public NameValueCollection QueryString { get; }

        public async Task<Stream> ReadStreamAsync() => new MemoryStream(await ReadBytesAsync());
        public async Task<byte[]> ReadBytesAsync() => await getContentAsync();
        public async Task<string> ReadStringAsync() => ContentEncoding.GetString(await ReadBytesAsync());

        public HttpRequestWrap(
            string authorization, 
            string mediaType, 
            long contentLength, 
            System.Text.Encoding contentEncoding, 
            NameValueCollection queryString,
            Func<Task<byte[]>> getContentAsync)
        {
            Authorization = authorization;
            MediaType = mediaType;
            ContentLength = contentLength;
            ContentEncoding = contentEncoding;
            QueryString = queryString;
            this.getContentAsync = getContentAsync;
        }
    }
}