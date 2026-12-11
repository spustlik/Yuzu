using Yuzu.Common;

namespace edmGenerator
{
    public class CommandLine : CommandLineBase
    {
        public CommandLine(string[] args)
        {
            ParseArgs(args);
            Source = Strings.FirstOrDefault();
            if (String.IsNullOrEmpty(TargetPath))
                TargetPath = Path.GetDirectoryName(Source);
        }
        protected override void ParseSwitch(string nameLower, string? value, ref bool remove)
        {
            switch (nameLower)
            {
                case "verbose":
                    Verbose = GetBoolOrTrue(value);
                    break;
                case "target":
                    TargetPath = value;
                    break;
                case "schema":
                    GenerateJsonSchema = value;
                    break;
                default:
                    base.ParseSwitch(nameLower, value, ref remove);
                    break;

            }
        }

        public string Source { get; }
        public string TargetPath { get; private set; }
        public bool Verbose { get; private set; }
        public string GenerateJsonSchema { get; set; }

        public StrategyOptions Options { get; } = new StrategyOptions();
        public override void ShowHelp(string exe)
        {
            var help = CommandLineBase.GetHelpFromClass<StrategyOptions>();
            Console.WriteLine(@$"
{exe} source [...options]
source - source edm file or config json file
options:
/target:<path> - path of target files (or source folder will be used)
/verbose - verbose output
{help}
".Trim());
        }

    }
}


