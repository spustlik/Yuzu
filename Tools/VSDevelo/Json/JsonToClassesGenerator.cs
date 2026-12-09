using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VSDevelo.Json
{
    public class JsonToClassesGenerator
    {
        private StructContext _context;
        public bool OmitJsonPropertyNameAttribute { get; set; }
        public bool DoNotOrderByName { get; set; }
        public bool DisableWarnings { get; set; }
        //public bool SameObjectsMode { get; set; }
        public StructContext GetStruct(JsonDocument doc, string rootName)
        {
            _context = new StructContext();
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new Exception($"Generation of another else than object is not implmented: {doc.RootElement.ValueKind}");
            var s = GetElementStruct(doc.RootElement);
            s.ClassName = ToIdent(rootName);
            SetNames(_context);
            return _context;
        }

        public class StructContext
        {
            public List<StructObject> Structures { get; } = new List<StructObject>();
            public IEnumerable<(StructProp property, StructObject owner)> GetProperties() => Structures.SelectMany(s => s.Properties.Select(p => (property: p, owner: s)));
            public void ReplaceInProps(StructObject old, StructObject nw)
            {
                foreach (var p in GetProperties().Where(x => x.property.StructTypeRef == old))
                {
                    p.property.StructTypeRef = nw;
                }
            }
        }
        public class StructObject
        {
            public StructObject GenerateBaseObject { get; set; }
            public string Comment { get; set; }
            public string Warning { get; set; }
            public string ClassName { get; set; }
            public List<StructProp> Properties { get; } = new List<StructProp>();
            public int GetPropsHash() => String.Join("|", Properties.Select(p => p.ToString()).OrderBy(x => x)).GetHashCode();
        }
        public class StructProp
        {
            public string Name { get; set; }
            public string Type { get; set; } //can be null, if StructTypeRef is used
            public bool IsArray { get; set; }
            public StructObject StructTypeRef { get; set; } //only for arrays of obj, or obj 
            public string Comment { get; set; }
            public override string ToString() => $"{Name}:{Type ?? StructTypeRef?.GetPropsHash().ToString()}{(IsArray ? "[]" : "")}";
        }

        private void SetNames(StructContext context)
        {
            foreach (var s in context.Structures)
            {
                var name = s.ClassName;
                if (!String.IsNullOrEmpty(name))
                    continue;
                name = "_" + s.GetPropsHash().ToString("X8");
                name = ToIdent(name);
                s.ClassName = name;
            }
        }

        public void Analyze(StructContext context)
        {
            foreach (var cls in context.Structures.Where(s => s.Properties.Count == 0))
                cls.Warning = "Empty object";
            //find same structures
            // same name and same struct - possible match, replace
            foreach (var g in context.Structures.GroupBy(s => (s.ClassName, s.GetPropsHash())).ToArray())
            {
                if (g.Count() <= 1) continue;
                var leave = g.First();
                foreach (var r in g.Skip(1).ToArray())
                {
                    context.ReplaceInProps(r, leave);
                    context.Structures.Remove(r);
                }
            }
            //find not same name, but same structure
            // can be coincident, or reason
            // replace with base class and inherited classes
            foreach (var g in context.Structures.GroupBy(s => s.GetPropsHash()).ToArray())
            {
                if (g.Count() <= 1) continue;
                if (g.First().Properties.Count == 0) continue;
                var baseObj = new StructObject();
                baseObj.ClassName = g.First().ClassName + "Base";
                baseObj.Properties.AddRange(g.First().Properties);
                context.Structures.Insert(context.Structures.IndexOf(g.First()), baseObj);
                foreach (var r in g)
                {
                    r.Properties.Clear();
                    r.GenerateBaseObject = baseObj;
                }
            }
            //find same names with different structures
            // just rename with index
            foreach (var g in context.Structures.GroupBy(s => s.ClassName))
            {
                if (g.Count() <= 1) continue;
                int i = 0;
                foreach (var s in g)
                    s.ClassName += "_" + (++i);
            }
        }
        private StructObject GetElementStruct(JsonElement ele)
        {
            var s = new StructObject();
            _context.Structures.Add(s);
            foreach (var prop in ele.EnumerateObject())
            {
                GetPropertyStruct(prop, s);
            }

            //if already there, remove it
            //var hash = s.GetPropsHash();
            //var foundSame = _context.Structures.FirstOrDefault(x => s != x && hash == x.GetPropsHash());
            //if (foundSame != null)
            //    _context.Structures.Remove(s);
            return s;
        }

        private StructProp GetPropertyStruct(JsonProperty prop, StructObject targetObj)
        {
            var value = prop.Value;
            var targetProperty = new StructProp() { Name = prop.Name, Type = "???" };
            targetObj.Properties.Add(targetProperty);
            if (value.ValueKind == JsonValueKind.Undefined)
            {
                targetProperty.Type = "undefined";
                return targetProperty;
            }
            if (value.ValueKind == JsonValueKind.Null)
            {
                targetProperty.Type = "_null_";
                return targetProperty;
            }
            if (IsSimpleType(value, out var type))
            {
                targetProperty.Type = type;
                return targetProperty;
            }
            if (value.ValueKind == JsonValueKind.Array)
            {
                targetProperty.IsArray = true;
                //only first item, todo: can merge others
                if (value.GetArrayLength() == 0)
                {
                    return targetProperty;
                }
                var firstItem = value[0];
                if (IsSimpleType(firstItem, out var simpleType))
                {
                    targetProperty.Type = simpleType;
                    return targetProperty;
                }
                var s = GetElementStruct(firstItem);
                s.ClassName = ToIdent(prop.Name, isArray: true);
                targetProperty.Type = null;
                targetProperty.StructTypeRef = s;
                return targetProperty;
            }
            if (value.ValueKind == JsonValueKind.Object)
            {
                var s = GetElementStruct(value);
                s.ClassName = ToIdent(prop.Name);
                targetProperty.Type = null;
                targetProperty.StructTypeRef = s;
                return targetProperty;
            }
            throw new InvalidOperationException($"Unknown kind '{value.ValueKind}' of property '{prop.Name}'");
        }

        private bool IsNullOrUndefined(JsonValueKind kind)
        {
            return kind == JsonValueKind.Null || kind == JsonValueKind.Undefined;
        }

        private bool IsSimpleType(JsonElement ele, out string simpleType)
        {
            simpleType = null;
            switch (ele.ValueKind)
            {
                case JsonValueKind.String:
                    simpleType = GetTypeFromString(ele);
                    return true;
                case JsonValueKind.Number:
                    {
                        simpleType = "decimal";
                        var s = ele.GetRawText();
                        if (!s.Contains("."))
                            simpleType = "int";
                        return true;
                    }
                case JsonValueKind.True:
                    simpleType = "bool";
                    return true;
                case JsonValueKind.False:
                    simpleType = "bool";
                    return true;
                default:
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                case JsonValueKind.Object:
                case JsonValueKind.Array:
                    break;
            }
            return false;
        }

        private static Regex _dRegex = new Regex(@"^(\d{4})-(\d{2})-(\d{2})(Z)?$");
        private static Regex _dtRegex = new Regex(@"^(\d{4})-(\d{2})-(\d{2})[T](\d{2}):(\d{2}):(\d{2})\.(\d+)(Z)?$");
        private static string GetTypeFromString(JsonElement ele)
        {
            var simpleType = "string";
            var s = ele.GetRawText().Trim('"');
            if (s.StartsWith("{") && s.EndsWith("}"))
            {
                s = s.Trim('{', '}');
                simpleType = s;
            }
            else
            {
                if (_dtRegex.IsMatch(s) || _dRegex.IsMatch(s))
                    simpleType = "DateTime";
            }
            return simpleType;
        }

        //-------c# generator
        public void Generate(StructContext context, OutputFormatter o, string ns)
        {
            _context = context;
            if (!OmitJsonPropertyNameAttribute)
                o.AppendLine(@"using System.Text.Json.Serialization;");
            o.AppendLine($"namespace {ns}");
            o.PushIndent("{");
            if (_context.Structures.Count > 0)
            {
                GenerateStructClass(_context.Structures.First(), o);
                var other = _context.Structures.Skip(1);
                if (!DoNotOrderByName)
                    other = other.OrderBy(x => x.ClassName);
                foreach (var s in other)
                {
                    GenerateStructClass(s, o);
                }
            }
            o.Pop_Indent("}");
        }

        private void GenerateStructClass(StructObject obj, OutputFormatter o)
        {
            if (!String.IsNullOrEmpty(obj.Comment))
            {
                foreach (var line in obj.Comment.Split('\n'))
                    o.AppendLine("//" + line);
            }
            if (!DisableWarnings && !String.IsNullOrEmpty(obj.Warning))
                o.AppendLine($"# warning {obj.Warning}");
            var baseClass = obj.GenerateBaseObject == null ? "" : $" : {obj.GenerateBaseObject.ClassName}";
            o.AppendLine($"public class {obj.ClassName}{baseClass}");
            o.PushIndent("{");
            foreach (var prop in obj.Properties)
            {
                GenerateProperty(prop, o);
            }
            o.Pop_Indent("}");
            o.AppendLine("");
        }

        private void GenerateProperty(StructProp prop, OutputFormatter o)
        {
            var at = OmitJsonPropertyNameAttribute ? "" : $"[JsonPropertyName(\"{prop.Name}\")] ";
            var name = ToIdent(prop.Name);
            var type = prop.Type;
            if (String.IsNullOrEmpty(type))
                type = prop.StructTypeRef.ClassName;
            if (prop.IsArray)
                type += "[]";
            var cmt = "";
            if (!String.IsNullOrEmpty(prop.Comment))
                cmt = " //" + prop.Comment;
            o.AppendLine($"{at}public {type} {name} {{ get; set; }}{cmt}");
        }
        private string ToIdent(string name, bool isArray = false)
        {
            name = name.Replace(".", "_");
            name = name.Substring(0, 1).ToUpper() + name.Substring(1);
            if (isArray) name = Singularize(name);
            return name;
        }

        private string Singularize(string word)
        {
            string SubstringEx(string s, int start, int lengthOrNegativeFromEnd)
            {
                if (lengthOrNegativeFromEnd < 0)
                    return s.Substring(start, s.Length + lengthOrNegativeFromEnd);
                return s.Substring(start, lengthOrNegativeFromEnd);
            }
            if (word.EndsWith("ies", StringComparison.OrdinalIgnoreCase))
                return SubstringEx(word,0,-3) + "y"; // e.g., Categories -> Category

            if (word.EndsWith("es", StringComparison.OrdinalIgnoreCase))
                return SubstringEx(word,0,-2);       // e.g., Foxes -> Fox

            if (word.EndsWith("s", StringComparison.OrdinalIgnoreCase) && !word.EndsWith("ss", StringComparison.OrdinalIgnoreCase))
                return SubstringEx(word,0,-1);       // e.g., Cars -> Car
            return word;
        }
    }
}
