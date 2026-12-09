using Microsoft.Extensions.Primitives;

namespace SkillDevelo.Common.Api
{
    public static class HttpExtensions
    {
        public static Dictionary<string, string> ToStringDictionary(
            this IEnumerable<KeyValuePair<string, StringValues>> headers, bool joinMoreValues = false)
        {
            if (headers == null)
                return new();
            Func<IEnumerable<string>, string> getValue = joinMoreValues ? 
                    values => string.Join(",", values) : 
                    values => values.First();
            return headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => getValue(h.Value));
        }
    }
}
