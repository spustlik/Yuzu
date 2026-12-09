using edmGenerator;
using Yuzu.Common;

namespace EdmEFGenerator
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            var cli = new Cli();
            cli.Main(new CommandLine(args));
        }
    }

}