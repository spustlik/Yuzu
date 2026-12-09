using Microsoft.Extensions.Logging;

namespace SkillDevelo.Common.IntervalServices
{
    public class EmptyService : IIntervalService
    {
        private readonly ILogger logger;

        public EmptyService(ILogger<EmptyService> logger)
        {
            this.logger = logger;
        }
        public async Task RunAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation($"Do nothing");
            await Task.Delay(1000);
        }
    }
}
