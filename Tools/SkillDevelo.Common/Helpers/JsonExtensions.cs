using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace SkillDevelo.Common
{
    public static class JsonExtensions
    {
        public static JsonElement? FindProperty(this JsonElement ele, string propertyName)
        {
            if (ele.TryGetProperty(propertyName, out var r))
                return r;
            return null;
        }
    }
}
