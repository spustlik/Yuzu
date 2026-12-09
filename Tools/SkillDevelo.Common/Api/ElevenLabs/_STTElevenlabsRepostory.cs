using FluentFTP;
using Newtonsoft.Json.Linq;
using SkillDriver.Api.Models;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace SkillDriver.Api.Repositories.ExternalAI.STT
{
    public class STTElevenlabsRepostory : ISTTProvider
    {
        private static readonly string PREFIX = "elevenlabs_";

        async Task<STTResponse> ISTTProvider.CallAPI(HttpClient httpClient, string[] urls, AI_STTSettings settings, bool isBAckup, Func<JObject, DateTime, Task> logRequest)
        {
            var result = new STTResponse();
            var jRequest = new JObject();
            if (settings == null)
                return result;

            settings.Model = settings.Model.Replace(PREFIX, "");
            jRequest["fileUrl"] = string.Join(", ", urls);
            // The request is logged right before the upload, not once the call returns - a call that
            // hangs would otherwise leave no trace at all, which reads as if it never started.
            bool requestLogged = false;
            try
            {
                using (var ftpClient = await FTPSkilldriver.CreateAndConnectFtpAsync())
                {
                    using (var combinedStream = new CombinedStream(ftpClient, urls))
                    {
                        result = await (new ElevenlabsAPI()).STT(httpClient, settings, jRequest, isBAckup, combinedStream, async () =>
                        {
                            requestLogged = true;
                            await logRequest(jRequest, DateTime.Now);
                        });
                    }
                }
            }
            finally
            {
                // Failed before the upload (FTP connect, building the request).
                if (!requestLogged)
                    await logRequest(jRequest, DateTime.Now);
            }

            return result;
        }
    }


    public class CombinedStream : Stream
    {
        private readonly AsyncFtpClient _ftpClient;
        private readonly string[] _files;
        private Stream _currentStream;
        private int _currentIndex = 0;

        public CombinedStream(AsyncFtpClient ftpClient, string[] files)
        {
            _ftpClient = ftpClient ?? throw new ArgumentNullException(nameof(ftpClient));
            _files = files;
        }

        private async Task<bool> OpenNextStreamAsync()
        {
            _currentStream?.Dispose();

            if (_currentIndex >= _files.Length)
            {
                _currentStream = null;
                return false;
            }

            var file = _files[_currentIndex];
            var newUrl = file.Replace(FTPSkilldriver.PublicUrl, $"{FTPSkilldriver.ServerFolder}/");

            _currentStream = await _ftpClient.OpenRead(newUrl).ConfigureAwait(false);
            _currentIndex++;
            return _currentStream != null;
        }

        public override async Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            System.Threading.CancellationToken cancellationToken)
        {
            if (_currentStream == null)
            {
                bool opened = await OpenNextStreamAsync().ConfigureAwait(false);
                if (!opened) return 0;
            }

            while (true)
            {
                if (_currentStream == null)
                    return 0;

                int bytesRead = await _currentStream
                    .ReadAsync(buffer, offset, count, cancellationToken)
                    .ConfigureAwait(false);

                if (bytesRead > 0)
                    return bytesRead;

                bool hasNext = await OpenNextStreamAsync().ConfigureAwait(false);
                if (!hasNext)
                    return 0;
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return ReadAsync(buffer, offset, count).GetAwaiter().GetResult();
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            // HttpClient disposes the request content, the caller's using disposes it again.
            _currentStream?.Dispose();
            _currentStream = null;
            base.Dispose(disposing);
        }
    }

    public class AsyncStreamContent : HttpContent
    {
        private readonly Stream _stream;

        public AsyncStreamContent(Stream stream)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext context)
        {
            byte[] buffer = new byte[81920];
            int bytesRead;

            while ((bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                await stream.WriteAsync(buffer, 0, bytesRead);
            }
            await stream.FlushAsync();
        }

        protected override bool TryComputeLength(out long length)
        {
            length = -1;
            return false;
        }
        protected override void Dispose(bool disposing)
        {
            _stream?.Dispose();
            base.Dispose(disposing);
        }
    }
}