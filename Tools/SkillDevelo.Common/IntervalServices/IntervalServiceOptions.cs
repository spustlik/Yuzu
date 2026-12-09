namespace SkillDevelo.Common.IntervalServices
{
    public class IntervalServiceOptions
    {
        public List<IntervalServiceConfiguration> IntervalServices { get; } = new();
        public IntervalServiceOptions AddIntervalService<TSvc>(TimeSpan interval)
            where TSvc : class, IIntervalService
        {
            return AddIntervalService<TSvc>(cfg=>cfg.Interval = interval);
        }

        public IntervalServiceOptions AddIntervalService<TSvc>(Action<IntervalServiceConfiguration> configure) 
            where TSvc : class, IIntervalService
        {
            var cfg = new IntervalServiceConfiguration(typeof(TSvc), TimeSpan.FromMinutes(1));
            configure(cfg);
            return AddIntervalService(cfg);
        }

        public IntervalServiceOptions AddIntervalService(IntervalServiceConfiguration configuration)            
        {
            if (!configuration.ServiceType.IsAssignableTo(typeof(IIntervalService)))
                throw new ArgumentException("ServiceType must inherit from IIntervalService");
            if (configuration.ServiceType.IsAbstract)
                throw new ArgumentException("ServiceType cannot be abstract");
            IntervalServices.Add(configuration);
            return this;
        }
        public IntervalServiceOptions()
        {
        }
    }


}
