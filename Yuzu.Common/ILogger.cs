namespace Yuzu.Common
{
    public interface ILogger
    {
        void Log(LogType logType, string msg);
    }
    public enum LogType
    {
        Info,
        Trace,
        Debug,
        Warning,
        Error
    }
    public static class LogExtensions
    {
        public static void Debug(this ILogger logger, string msg)
        {
            logger?.Log(LogType.Debug, msg);
        }
        public static void Warning(this ILogger logger, string msg)
        {
            logger?.Log(LogType.Warning, msg);
        }
        public static void Error(this ILogger logger, Exception ex, string msg)
        {
            logger?.Log(LogType.Error, $"{ex.Message} - {msg}\n{ex}");
        }
    }

    public class LoggerHelper
    {
        public static Func<Type, ILogger> Factory { get; set; } = t => DefaultFactory(t.Name);

        public static ILogger DefaultFactory(string category) => null;

        public static ILogger GetConsole(Type type) => GetConsole(type.Name);

        public static ILogger GetConsole(string category) => new ConsoleLogger(category);

        public static string GetHex(byte[] data) => String.Join(" ", data.Select(x => x.ToString("X2")));

        public static string GetProps(object value, string separator = ", ")
        {
            Dictionary<string, object> props = ObjectToDictionary(value);
            foreach (var pair in props.ToArray())
            {
                var v = pair.Value;
                if (v == null || (v is string vs && string.IsNullOrEmpty(vs)))
                {
                    props.Remove(pair.Key);
                }
                else if (v is bool vb)
                {
                    if (vb == true)
                        props[pair.Key] = "";
                    else
                        props.Remove(pair.Key);
                }
            }
            static string pairToString(KeyValuePair<string, object> pair)
            {
                if (pair.Value is string s && String.IsNullOrEmpty(s))
                    return pair.Key;
                return $"{pair.Key}={pair.Value}";
            }
            return String.Join(separator, props.Select(pair => pairToString(pair)));

        }

        public static Dictionary<string, object> ObjectToDictionary(object value)
        {
            var r = new Dictionary<string, object>(); ;
            if (value == null) return r;
            var t = value.GetType();
            var props = t.GetProperties();
            foreach (var prop in props)
            {
                r.Add(prop.Name, prop.GetValue(value));
            }
            return r;
        }
    }

    class ConsoleLogger : ILogger
    {
        private string category;

        public ConsoleLogger(string category) => this.category = category;

        void ILogger.Log(LogType logType, string msg)
        {
            Console.WriteLine($"[{category}]{logType.ToString().ToUpperInvariant()}:{msg}");
        }
    }
}