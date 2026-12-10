using System.Reflection;

namespace Yuzu.Common
{
    public abstract class CliBase<TCmd> where TCmd : CommandLineBase
    {
        protected TCmd cmd;
        public void Main(TCmd cmd)
        {
            this.cmd = cmd;
            if (cmd.Help)
            {
                ShowHelp();
                Environment.Exit(0);
            }
            try
            {
                Execute();
            }
            catch (ApplicationException ax)
            {
                Console.WriteLine($"[Error]: {ax.Message}");
                ShowHelp();
                Environment.Exit(1);
            }
            catch (Exception e)
            {
                Console.WriteLine($"[Error]: {e.Message}");
                Console.WriteLine(e);
                ShowHelp();
                Environment.Exit(1);
            }
        }
        protected void ShowHelp()
        {
            var exe = Path.GetFileName((Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).Location);
            DoShowHelp(exe);
        }
        protected abstract void DoShowHelp(string exe);
        protected abstract Task Execute();
    }

}