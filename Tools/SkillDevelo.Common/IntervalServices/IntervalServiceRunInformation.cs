namespace SkillDevelo.Common.IntervalServices
{
    public class IntervalServiceRunInformation
    {
        public IntervalServiceConfiguration Configuration { get; set; }
        public DateTime LastRun { get; private set; }
        public DateTime StartForNextRun { get; set; }
        private int isRunning = 0;
        public bool IsRunning => isRunning != 0;
        private int runCount;
        public int RunCount => runCount;

        public IntervalServiceRunInformation(IntervalServiceConfiguration configuration)
        {
            Configuration = configuration;
        }

        public void Running(bool isRunning)
        {
            if (isRunning)
            {
                Interlocked.Increment(ref runCount);
                Interlocked.CompareExchange(ref this.isRunning, 1, 0);
                LastRun = DateTime.Now;
                StartForNextRun = LastRun;
                if (Configuration.RunOnce)
                    StartForNextRun = DateTime.MaxValue;
            }
            else
            {
                Interlocked.Decrement(ref runCount);
                Interlocked.CompareExchange(ref this.isRunning, 0, 1);
            }
        }
    }
}
