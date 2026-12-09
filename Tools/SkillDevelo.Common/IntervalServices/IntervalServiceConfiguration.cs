namespace SkillDevelo.Common.IntervalServices
{
    public class IntervalServiceConfiguration
    {
        public Type ServiceType { get; set; }
        public TimeSpan Interval { get; set; }
        public bool AllowParallel { get; set; }
        public TimeSpan StartupDelay { get; set; }
        public string ServiceName { get; set; }
        public bool RunOnce { get; set; }

        public IntervalServiceConfiguration(
            Type serviceType, 
            TimeSpan interval, bool allowParallel = false, TimeSpan startupDelay = default, string serviceName = default, bool runOnce = false)
        {
            ServiceType = serviceType;
            Interval = interval;
            AllowParallel = allowParallel;
            StartupDelay = startupDelay;
            ServiceName = serviceName ?? serviceType.Name;
            RunOnce = runOnce;
        }
    }
}
