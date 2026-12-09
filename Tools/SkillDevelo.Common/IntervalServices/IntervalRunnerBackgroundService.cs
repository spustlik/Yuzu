using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace SkillDevelo.Common.IntervalServices
{
    //service running other interval services from code config
    //to configure use in your ConfigureServices():
    // services.AddIntervalRunService(opts =>
    // {
    //   opts.AddIntervalService<MyIntervalService>(TimeSpan.FromSeconds(30));
    // }
    public class IntervalRunnerBackgroundService : BackgroundService, IIntervalRunnerService
    {
        public readonly TimeSpan EMPTY_INTERVAL = TimeSpan.FromMinutes(1);
        private readonly IServiceProvider serviceProvider;
        private readonly ILogger logger;
        private readonly IntervalServiceOptions options;
        private readonly List<IntervalServiceRunInformation> runningServices = new();

        public IntervalRunnerBackgroundService(
            IServiceProvider serviceProvider,
            ILoggerFactory loggerFactory,
            IntervalServiceOptions options)
        {
            this.serviceProvider = serviceProvider;
            this.logger = loggerFactory.CreateLogger("IntervalBg");
            this.options = options;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation($"Started {GetType().Name} with {options.IntervalServices.Count()} services");
            SyncOptions(); //config not monitored, do it once
            while (!stoppingToken.IsCancellationRequested)
            {
                if (runningServices.Count == 0)
                {
                    await Task.Delay(EMPTY_INTERVAL, stoppingToken);
                    continue;
                }

                var (runAt, svc) = FindNextServiceRun();
                if (svc == null)
                    continue;
                var delay = runAt - DateTime.Now;
                //logger.LogInformation($"Delaying {delay.TotalSeconds}s to run {svc.Configuration.ServiceName}/{svc.RunningCount}");
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, stoppingToken);
                if (!svc.Configuration.AllowParallel && svc.RunCount > 0)
                    continue;
                logger.LogInformation($"Starting service thread {svc.Configuration.ServiceName}");
                svc.Running(true);
                var _ = Task.Run(async () =>
                    {
                        await RunService(svc, stoppingToken);
                        svc.Running(false);
                    },
                    stoppingToken);
            }
        }

        private async Task RunService(IntervalServiceRunInformation svcInfo, CancellationToken stoppingToken)
        {
            using (var scope = serviceProvider.CreateScope())
            {
                try
                {
                    logger.LogInformation($">Starting service {svcInfo.Configuration.ServiceName} in own scope");
                    var sw = new Stopwatch();
                    IIntervalService instance = CreateServiceInstance(svcInfo, scope);
                    sw.Start();
                    await instance.RunAsync(stoppingToken);
                    logger.LogInformation($"<Service {svcInfo.Configuration.ServiceName} ended at {sw.ElapsedMilliseconds} ms");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Error: service {svcInfo.Configuration.ServiceName} {ex.Message}");
                    //if not catched, IntervalService will stop...
                }
            }
        }

        private static IIntervalService CreateServiceInstance(IntervalServiceRunInformation svcInfo, IServiceScope scope)
        {
            var svc = scope.ServiceProvider.GetService(svcInfo.Configuration.ServiceType);
            if (svc is IIntervalService svcInt)
                return svcInt;
            throw new InvalidOperationException($"Cannot create IntervalService {svcInfo.Configuration.ServiceName} from type {svcInfo.Configuration.ServiceType.FullName}");
        }

        private (DateTime runAt, IntervalServiceRunInformation? svc) FindNextServiceRun()
        {
            DateTime now = DateTime.Now;
            DateTime runAt = now;

            IntervalServiceRunInformation? svc = null;
            foreach (var info in runningServices)
            {
                if (info.StartForNextRun == DateTime.MaxValue)
                    continue;
                if(info.IsRunning && !info.Configuration.AllowParallel)
                    continue;
                if (info.StartForNextRun == default)
                {
                    var delay = info.Configuration.StartupDelay;
                    if (delay == TimeSpan.MaxValue)
                    {
                        delay = TimeSpan.FromMilliseconds(new Random().Next(
                            (int)(info.Configuration.Interval.TotalMilliseconds / 10),
                            (int)info.Configuration.Interval.TotalMilliseconds));
                    }
                    //ensure to run now, but with delayed start
                    info.StartForNextRun = now - (info.Configuration.Interval - delay);
                    logger.LogDebug($"Service {info.Configuration.ServiceName} not yet started, startup delay = {delay}, LastRun set to {info.LastRun}");
                }
                var r = info.StartForNextRun.Add(info.Configuration.Interval);
                if (r <= runAt)
                {
                    runAt = r;
                    svc = info;
                }
            }
            if (svc != null)
                logger.LogDebug($"Next service run: {svc.Configuration.ServiceName} at {runAt}");
            return (runAt, svc);
        }

        private void SyncOptions()
        {
            var added = 0;
            var deleted = 0;
            foreach (var opt in options.IntervalServices)
            {
                var info = runningServices.FirstOrDefault(x => x.Configuration.ServiceName == opt.ServiceName);
                if (info != null)
                {
                    info.Configuration = opt;
                    continue;
                }
                var svc = new IntervalServiceRunInformation(opt);
                runningServices.Add(svc);
                added++;
            }

            foreach (var svc in runningServices.ToArray())
            {
                var opt = options.IntervalServices.FirstOrDefault(o => o.ServiceName == svc.Configuration.ServiceName);
                if (opt != null)
                    continue;
                runningServices.Remove(svc);
                deleted++;
            }
            if (added > 0 || deleted > 0)
                logger.LogInformation($"Services synced, {added} added, {deleted} deleted");
        }

        IEnumerable<IntervalServiceRunInformation> IIntervalRunnerService.GetServices()
        {
            return runningServices;
        }
    }
}
