namespace Yuzu.Common
{
    public class CommandLineBase
    {
        private const char QUOTE = '"';
        private const char SWITCH = '/';
        private const char SWITCH_SEPARATOR = ':';

        public List<string> Strings { get; } = new List<string>();
        public Dictionary<string, string> Switches { get; } = new Dictionary<string, string>();
        public bool Help { get; private set; }

        public void ParseArgs(string[] args)
        {
            foreach (var _a in args)
            {
                var a = _a.Trim(QUOTE).ToString();
                if (!a.StartsWith(SWITCH))
                {
                    Strings.Add(a);
                    continue;
                }
                var cmd = a.TrimStart(SWITCH).ToString();
                var parts = cmd.Split(SWITCH_SEPARATOR, 2);
                Switches.Add(parts[0].ToLowerInvariant(), parts.Skip(1).FirstOrDefault());
            }
            Help = Switches.ContainsKey("help") || Switches.ContainsKey("?");
        }

    }
}