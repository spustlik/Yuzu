using Aquasoft.DataModeler.EntityDataModel;

namespace edmGenerator
{
    public class GeneratorStrategy
    {
        public StrategyOptions Options { get; set; } = new StrategyOptions();
        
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
            if (Options.DisablePlurals)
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
            if (string.IsNullOrEmpty(ns) || ns == Options.DefaultNamespace)
                return name;
            if (ns.StartsWith(Options.DefaultNamespace + "."))
                return $"{ns.Substring(Options.DefaultNamespace!.Length + 1)}.{name}";
            return $"{ns}.{name}";
        }
        public string GetNullableType(bool allowNull, string type)
        {
            if (!allowNull || Options.DisableNullableTypes) return type;
            return type + "?";
        }

        public string GetShortName(string fullName)
        {
            if (fullName.StartsWith(Options.DefaultNamespace + "."))
                fullName = fullName.Substring(Options.DefaultNamespace.Length + 1);
            return fullName;
        }
        public string GetVirtual()
        {
            return Options.DisableVirtualProps ? "" : "virtual ";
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
            if (!Options.EnableRefFK && name.EndsWith("Ref"))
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

        public string GetMemberType(DataMember dm)
        {
            string real;
            switch (dm.DataType)
            {
                case DataTypesEnum.Binary:
                    real = "byte[]";
                    break;
                case DataTypesEnum.Key:
                    real = "Guid";
                    break;
                default:
                    real = dm.GetRealDataType(fullName: false);
                    break;
            }
            return GetNullableType(dm.AllowNull, real);
        }

        public string GetSqlType(string sqlType)
        {
            if (Options.EnableUnicode)
                return "N" + sqlType; // VARCHAR(MAX)=>NVARCHAR(MAX)
            return sqlType;
        }

        public string GetDescriptionFromCaption(string caption)
        {
            if (!Options.EnableDescription) return null!;
            return $"[Description(\"{caption}\")]";
        }
    }


}
