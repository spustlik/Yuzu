using Aquasoft.DataModeler.EntityDataModel;

namespace edmGenerator
{
    public class GeneratorStrategy
    {
        public bool DisableNullableTypes { get; set; } = false;
        public bool UseVirtualProps { get; set; } = false;
        public bool UseRefFK { get; set; } = false;
        public bool GenerateFKProps { get; set; } = true;
        public string DefaultNamespace { get; set; }
        public bool EnablePlurals { get; set; } = true;
        public GeneratorStrategy(string defaultNamespace)
        {
            DefaultNamespace = defaultNamespace;
        }
        public string GetEntityClassName(BusinessEntity entity)
        {
            return GetNsName(entity.NameSpace, entity.Name);
        }
        public string GetEnumName(EnumEntity enm)
        {
            return GetNsName(enm.NameSpace, enm.Name);
        }
        public string GetPluralName(string name)
        {
            if (!EnablePlurals)
                return name;
            if (name.EndsWith("y"))
                return name.Substring(0, name.Length - 1) + "ies";
            var esSuffixes = new string[] { "s", "x", "z", "ch", "sh" };
            if (esSuffixes.Any(s => name.EndsWith(s)))
                return name + "es";
            if (!name.EndsWith("s"))
                return name + "s";
            return name;
        }

        public string GetNsName(string ns, string name)
        {
            if (string.IsNullOrEmpty(ns) || ns == DefaultNamespace)
                return name;
            if (ns.StartsWith(DefaultNamespace + "."))
                return $"{ns.Substring(DefaultNamespace!.Length + 1)}.{name}";
            return $"{ns}.{name}";
        }
        public string GetNullableType(bool allowNull, string type)
        {
            if (!allowNull || DisableNullableTypes) return type;
            return type + "?";
        }

        public string GetShortName(string fullName)
        {
            if (fullName.StartsWith(DefaultNamespace + "."))
                fullName = fullName.Substring(DefaultNamespace.Length + 1);
            return fullName;
        }
        public string GetVirtual()
        {
            return UseVirtualProps ? "virtual " : "";
        }
        public string GetCollectionType(string type, bool intf = true)
        {
            if (!intf) return $"List<{type}>";
            return $"ICollection<{type}>";
        }

        public string GetRefName(IReference r)
        {
            var name = r.CodeName;
            return GetRefName(name);
        }

        public string GetRefName(string name)
        {
            if (!UseRefFK && name.EndsWith("Ref"))
                name = name.Substring(0, name.Length - 3);
            return name;
        }

        public string GetFkName(string name)
        {
            return name + "Id";
        }

        public string GetFkType()
        {
            return "int";
        }
    }
}
