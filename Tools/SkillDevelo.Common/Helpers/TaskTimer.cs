using System;
using System.Collections.Generic;
using System.Text;

namespace SkillDevelo.Common.Helpers
{
    public class TaskTimer
    {
        private CancellationTokenSource? _cts;
        private readonly object _lock = new();
        public bool IsRunning => _cts != null;
        public void StartOrRestart(TimeSpan delay, Func<Task> action)
        {
            lock (_lock)
            {
                _cts?.Cancel();
                _cts?.Dispose();

                _cts = new CancellationTokenSource();
                var token = _cts.Token;

                _ = Task.Run(async () =>
                {
                    if (await Task.Factory.CancellableDelay(delay, token))
                    {
                        await action();
                    }
                    this.Stop();
                });
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;
            }
        }
    }
}
