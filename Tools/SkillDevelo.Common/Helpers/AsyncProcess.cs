using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text;

namespace SkillDevelo.Common.Helpers
{
    public class AsyncProcess
    {
        private ILogger _log;
        private Process? _runningProcess;
        private TaskCompletionSource<int>? _taskCompletionSource;
        private string _executablePath;

        public string? Arguments { get; set; }
        public bool ProcessStarted { get; private set; }
        public bool IsProcessRunning { get { return ProcessStarted && _runningProcess != null; } }

        public StringBuilder Error { get; } = new StringBuilder();

        public Action<Stream>? OnStandardInputWrite { get; set; }
        /// <summary>
        /// called on each oputput data received
        /// when output ends, it is called with null param!
        /// </summary>
        public Action<byte[]?>? OnStandardOutputData { get; set; }
        /// <summary>
        /// String with stdout of process, filled only when <see cref="OnStandardOutputData"/> is not used.
        /// <see cref="AppendOutputDataAsString"/> can be used to fill it manually.
        /// </summary>
        public StringBuilder StandardOutput { get; } = new StringBuilder();

        public AsyncProcess(string executablePath, ILogger log)
        {
            _log = log;
            _executablePath = executablePath;
        }

        /// <summary>
        /// starts .exe process and returns awaitable task, which will return 
        /// - when process ends normally (with exit code)
        /// - when process is killed
        /// </summary>
        /// <returns>
        /// exitCode of finished process
        /// </returns>
        public async Task<int> ExecuteAsync()
        {
            var presult = await StartProcess();
            _log.LogDebug($"Process exit code = {presult}");
            return presult;
        }

        private Task<int> StartProcess()
        {
            _runningProcess = CreateProcess();
            _taskCompletionSource = new TaskCompletionSource<int>();
            _log.LogDebug($"Starting process: {_runningProcess.StartInfo.FileName} {_runningProcess.StartInfo.Arguments}");
            if (!_runningProcess.Start())
            {
                throw new InvalidOperationException($"Could not start process {_runningProcess}");
            }
            if (OnStandardOutputData == null)
            {
                _runningProcess.BeginOutputReadLine();
            }
            else
            {
                _ = ReadOutputAsync();
            }
            _runningProcess.BeginErrorReadLine();
            if (OnStandardInputWrite != null)
            {
                _log.LogDebug($"Getting data for standard input");
                OnStandardInputWrite(_runningProcess.StandardInput.BaseStream);
            }
            ProcessStarted = true;
            return _taskCompletionSource!.Task;
        }

        protected virtual Process CreateProcess()
        {
            var process = new Process();
            process.StartInfo.FileName = _executablePath;
            process.StartInfo.Arguments = Arguments;
            process.StartInfo.RedirectStandardInput = OnStandardInputWrite != null;
            process.StartInfo.RedirectStandardOutput = true;// !StdOutputBinary;
            process.StartInfo.StandardOutputEncoding = Encoding.UTF8; //needed later
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.UseShellExecute = false;
            process.EnableRaisingEvents = true;
            process.Exited += (s, e) => DoProcessExit();
            StandardOutput.Clear();
            if (OnStandardOutputData == null)
            {
                process.OutputDataReceived += (s, r) => DoProcessOutputData(r);
            }
            Error.Clear();
            process.ErrorDataReceived += (s, r) => DoProcessErrorData(r);
            return process;
        }

        //https://stackoverflow.com/a/72513365
        private async Task ReadOutputAsync()
        {
            var buffer = new byte[81920];
            var s = _runningProcess!.StandardOutput.BaseStream;
            int cnt;
            do
            {
                Array.Clear(buffer, 0, buffer.Length); //just for clearance
                cnt = await s.ReadAsync(buffer, 0, buffer.Length);
                ProcessOutputBuffer(ref buffer, cnt);
            } while (cnt != 0);
        }

        protected virtual void ProcessOutputBuffer(ref byte[] buf, int nread)
        {
            if (nread == 0)
            {
                OnStandardOutputData?.Invoke(null);
                return;
            }
            var data = new byte[nread];
            Array.Copy(buf, data, nread);
            OnStandardOutputData?.Invoke(data);
        }
        public void AppendOutputDataAsString(ref byte[] data)
        {
            if (data != null)
                StandardOutput.Append(_runningProcess!.StartInfo!.StandardOutputEncoding!.GetString(data));
        }

        protected virtual void DoProcessErrorData(DataReceivedEventArgs args)
        {
            Error.AppendLine(args.Data);
        }

        protected virtual void DoProcessOutputData(DataReceivedEventArgs args)
        {
            StandardOutput.AppendLine(args.Data);
        }

        protected virtual void DoProcessExit()
        {
            lock (this)
            {
                try
                {
                    if (_runningProcess == null)
                    {
                        _taskCompletionSource!.SetResult(int.MaxValue);
                        return;
                    }
                    _taskCompletionSource!.SetResult(_runningProcess.ExitCode);
                    _runningProcess = null;
                    ProcessStarted = false;
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, $"OnProcessExit error");
                }
            }
        }

        public bool TryKill()
        {
            lock (this)
            {
                if (_runningProcess == null)
                    return false;
                _log.LogDebug("Killing process");
                try
                {
                    _runningProcess.Kill();
                    return true;
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, $"Kill process error");
                    return false;
                }
            }
        }

    }
}