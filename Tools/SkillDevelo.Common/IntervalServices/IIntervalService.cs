namespace SkillDevelo.Common.IntervalServices
{
    /// <summary>
    /// implememnt this in your interval service
    /// if you need some config, use factory extension meythod, DI in ctor 
    /// see IntervalRunnerBackgroundService for more
    /// </summary>
    public interface IIntervalService
    {
        Task RunAsync(CancellationToken stoppingToken);
    }

    /// <summary>
    /// get IntervalRunnerBackgroundService with
    /// serviceProvider.GetService<IntervalRunnerBackgroundService>() as IIntervalRunnerService
    /// to get info about running services
    /// </summary>
    public interface IIntervalRunnerService
    {
        IEnumerable<IntervalServiceRunInformation> GetServices();
    }
}
