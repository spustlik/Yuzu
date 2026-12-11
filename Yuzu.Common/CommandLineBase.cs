using System.ComponentModel;
using System.Text;

namespace Yuzu.Common
{
    public class CommandLineBase
    {
        private const char QUOTE = '"';
        private const char SWITCH = '/';
        private const char SWITCH_SEPARATOR = ':';

        public List<string> Strings { get; } = new List<string>();
        public Dictionary<string, string> Switches { get; } = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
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
                var s = a.TrimStart(SWITCH).ToString();
                var parts = s.Split(SWITCH_SEPARATOR, 2);
                var name = parts[0].ToLowerInvariant();
                var value = parts.Skip(1).FirstOrDefault();
                ProcessSwitch(name, value);
            }
        }

        public void EnsureEmptySwitches()
        {
            if (Switches.Count == 0) return;
            throw new ApplicationException($"Unknown switch {SWITCH}{Switches.First().Key}");
        }
        private void ProcessSwitch(string name, string? value)
        {
            if (name == "help" || name == "?")
            {
                Help = true;
                return; //do not add
            }
            bool remove = true;
            //this allows to use more switches
            ParseSwitch(name, value, ref remove);
            if (remove)
                return; //do not add
            Switches[name] = value;
        }

        protected bool GetBoolOrTrue(string value)
        {
            if (value == null)
                return true;
            value = value.ToUpperInvariant();
            if (value == "FALSE" || value == "0" || value == "NO")
                return false;
            return true;
        }
        protected virtual void ParseSwitch(string nameLower, string? value, ref bool remove)
        {
            remove = false;
        }

        public virtual void ShowHelp(string exe)
        {
        }

        public static string GetHelpFromClass<T>()
        {
            var props = TypeDescriptor.GetProperties(typeof(T));
            var help = new StringBuilder();
            foreach (var prop in props.OfType<PropertyDescriptor>())
            {
                GetPropHelp(prop, out var propHelp, out var valueHelp);
                help.AppendLine($"{SWITCH}{prop.Name}{valueHelp} - {propHelp}");
            }
            return help.ToString();
        }

        private static void GetPropHelp(PropertyDescriptor prop, out string propHelp, out string valueHelp)
        {
            propHelp = prop.Description;
            if (String.IsNullOrEmpty(propHelp))
            {
                if (prop.Name.StartsWith("Enable"))
                    propHelp = $"Enables {prop.Name.Substring(6)}";
                else if (prop.Name.StartsWith("Disable"))
                    propHelp = $"Disables{prop.Name.Substring(7)}";
                else
                    propHelp = $"Sets {prop.Name}";
            }
            valueHelp = "";
            if (prop.PropertyType == typeof(bool))
                valueHelp = "";// $"[{SWITCH_SEPARATOR}<true|false>]";
            else if (prop.PropertyType == typeof(string))
                valueHelp = $"{SWITCH_SEPARATOR}<string>";
            else
                valueHelp = $"{SWITCH_SEPARATOR}<{prop.PropertyType.Name.ToLowerInvariant()}>";
        }

        public void AssignSwitchesTo<T>(T data, bool remove)
        {
            var props = TypeDescriptor.GetProperties(typeof(T));
            foreach (var prop in props.OfType<PropertyDescriptor>())
            {
                if (!Switches.TryGetValue(prop.Name, out var sw))
                    continue;
                if (remove)
                    Switches.Remove(prop.Name);
                if (prop.PropertyType == typeof(bool))
                {
                    prop.SetValue(data, GetBoolOrTrue(sw));
                }
                else if (prop.PropertyType == typeof(string))
                {
                    prop.SetValue(data, sw);
                }
                else
                {
                    if (prop.Converter == null || !prop.Converter.CanConvertFrom(typeof(string)))
                        throw new ArgumentException($"Cannot find string converter for property {typeof(T).Name}.{prop.Name}");
                    var value = prop.Converter.ConvertFromString(sw);
                    prop.SetValue(data, value);
                }
            }

        }
    }
}