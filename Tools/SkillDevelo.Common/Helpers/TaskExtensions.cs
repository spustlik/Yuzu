using System;
using System.Collections.Generic;
using System.Text;

namespace SkillDevelo.Common.Helpers
{
    public static class TaskExtensions
    {
        /// <summary>
        /// returns false if cancelled, not raising exceptions
        /// </summary>
        public static async Task<bool> CancellableDelay(TimeSpan delay, CancellationToken cancellation)
        {
            Task delayTask = Task.Delay(delay);
            Task cancellationTask = Task.Delay(-1, cancellation);
            Task completedTask = await Task.WhenAny(delayTask, cancellationTask);
            return completedTask == delayTask && !cancellation.IsCancellationRequested;
        }

        /// <summary>
        /// only shortcut usable as Task.Factory.CancellableDelay
        /// </summary>
        public static Task<bool> CancellableDelay(this TaskFactory factory, TimeSpan delay, CancellationToken cancellation)
        {
            return CancellableDelay(delay, cancellation);
        }

    }
}
