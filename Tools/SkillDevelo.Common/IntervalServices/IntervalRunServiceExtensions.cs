using Microsoft.Extensions.DependencyInjection;

namespace SkillDevelo.Common.IntervalServices
{
    public static class IntervalRunServiceExtensions
    {
        public static IServiceCollection AddIntervalRunService(
            this IServiceCollection services,
            Action<IntervalServiceOptions> configure
            )
        {
            services.AddHostedServiceWithInterface<IntervalRunnerBackgroundService, IIntervalRunnerService>();
            var cfg = new IntervalServiceOptions();
            services.AddSingleton(cfg);
            configure(cfg);
            foreach (var svc in cfg.IntervalServices)
            {
                services.AddScoped(svc.ServiceType, svc.ServiceType);
            }
            return services;
        }

    }
}
