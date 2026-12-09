using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Web;

namespace SkillDevelo.Common.Api
{
    public class UrlQueryEncoder
    {
        public bool SkipUnderscored { get; set; }//skip props starting with _
        public string DateTimeFormat { get; set; } = "yyyyMMdd"; //or yyyyMMddTHH:mm:ss, if used question before T, it will be removed it time is 00:00
        public static T? EnumFromString<T>(string s) where T : struct
        {
            if (Enum.TryParse<T>(s, out var r))
                return r;
            return null;
        }
        public static string? StringFromEnum<T>(T? enm) where T : struct
        {
            return enm?.ToString();
        }

        /// <summary>
        /// converts object (typically anonymous) to Dict<str,str> for use in AddArgsToUrl.
        /// null values are skipped, string[] is converted to a,b,c, not-simple values are using p1.p2 syntax
        /// </summary>
        public Dictionary<string, string> ObjectToDictionary(object args)
        {
            //PERF:this can use lambda and cache 
            var result = new Dictionary<string, string>();
            if (args == null) return result;
            foreach (var pi in args.GetType().GetProperties())
            {
                if (pi.IsSpecialName) continue;
                if (SkipUnderscored && pi.Name.StartsWith('_'))
                    continue;
                var value = pi.GetValue(args);
                var s = GetStringValue(pi, value);
                if (s == null)
                    continue;
                var name = GetPropertyName(pi);
                result.Add(name, s);
            }
            return result;
        }

        protected virtual string GetPropertyName(PropertyInfo pi)
        {
            var jnAtName = pi.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name;
            return jnAtName ?? pi.Name;
        }

        protected virtual string? GetStringValue(PropertyInfo pi, object? value)
        {
            if (value == null) return null;
            if (value is string[] sa)
                return String.Join(",", sa);
            if (value is string s)
                return s;
            if (value.GetType().IsPrimitive)
            {
                //enum(custom), bool(1/0/exist/not exist)?
                if (value is double d)
                    return d.ToString(CultureInfo.InvariantCulture);
                if (value is float f)
                    return f.ToString(CultureInfo.InvariantCulture);
                if (value is DateTime dt)
                    return GetDtString(dt);
                return value.ToString();
            }
            else
            {
                //object or array
            }

            throw new Exception($"property {pi.Name} is not primitive or string and cannot be serialized into url, type={value.GetType().Name}");
        }

        protected virtual string? GetDtString(DateTime dt)
        {
            var f = DateTimeFormat;
            var i = f.IndexOf("?T");
            if (i >= 0)
            {
                if (dt.TimeOfDay == TimeSpan.Zero)
                    f = f.Substring(0, i);
                else
                    f = f.Substring(0, i) + f.Substring(i + 1); //remove '?'
            }
            return dt.ToString(f);
        }

        public string AddArgsToUrl(string url, Dictionary<string, string> dict)
        {
            if (dict.Count == 0)
                return url;
            var args = String.Join("&", dict.Select(pair => pair.Key + "=" + HttpUtility.UrlEncode(pair.Value)));
            if (!url.Contains('?'))
                return url + "?" + args;
            if (url.Contains('&'))
                return url + "&" + args;
            return url + args;
        }
    }
}