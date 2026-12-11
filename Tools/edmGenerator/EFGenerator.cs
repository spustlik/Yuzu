using Aquasoft.DataModeler.EntityDataModel;
using edmGenerator;
using Microsoft.VisualStudio.Modeling.Extensibility;

namespace EdmEFGenerator
{
    public class EFGenerator
    {
        public GeneratorStrategy Strategy { get; } = new GeneratorStrategy();

        public void GenerateDbContext(OutputFormatter o, DataModel edm)
        {
            o.AppendLine("using Microsoft.EntityFrameworkCore;");
            o.AppendLine($"namespace {Strategy.Options.DefaultNamespace}");
            o.PushIndent("{");
            {
                o.AppendLine($"public partial class {Strategy.Options.DbClassName}");
                o.PushIndent("{");
                foreach (var entity in edm.Elements.OfType<BusinessEntity>())
                {
                    var propName = Strategy.GetPluralName(entity.Name);
                    o.AppendLine($"public DbSet<{Strategy.GetEntityClassName(entity)}> {propName} {{ get; set; }}");
                }
                o.Pop_Indent("}");
            }
            o.Pop_Indent("}");
        }

        public void GenerateDbEntities(OutputFormatter o, DataModel edm)
        {
            o.AppendLine("using System.ComponentModel.DataAnnotations;");
            o.AppendLine("using System.ComponentModel.DataAnnotations.Schema;");
            o.AppendLine("using System.Runtime.Serialization;");
            if (Strategy.Options.EnableGuid)
                o.AppendLine("using System.Runtime.InteropServices;");
            o.AppendLine($"namespace {Strategy.Options.DefaultNamespace}");
            o.PushIndent("{");
            {
                foreach (var entity in edm.Elements.OfType<BusinessEntity>())
                {
                    GenerateDbEntity(entity, o);
                }
                foreach (var ee in edm.EnumEntities)
                {
                    GenerateDbEnum(ee, o);
                }
            }
            o.Pop_Indent("}");
        }

        private void GenerateDbEnum(EnumEntity ee, OutputFormatter o)
        {
            o.AppendLine(Strategy.GetDescriptionFromCaption(ee.Caption));
            o.AppendLine($"public enum {Strategy.GetEnumName(ee)}");
            o.PushIndent("{");
            GetEnumData(ee, out var useStrings, out var data);
            foreach (var ev in ee.EnumValues)
            {
                if (!String.IsNullOrEmpty(ev.Caption))
                    o.AppendLine($"//{ev.Caption}");
                o.AppendLine(Strategy.GetDescriptionFromCaption(ev.Caption));
                var s = $"{ev.Name}";
                if (useStrings)
                    o.AppendLine($"[EnumMember(Value = \"{data[ev].strValue}\")]");
                else
                    s += $" = {data[ev].intValue}";
                o.AppendLine($"{s},");
            }
            o.Pop_Indent("}");
        }

        record EnumData(string name, string strValue, int intValue);
        private void GetEnumData(EnumEntity ee, out bool useStrings, out Dictionary<EnumValue, EnumData> result)
        {
            useStrings = false;
            result = new Dictionary<EnumValue, EnumData>();
            if (ee.EnumValues.Count == 0)
                return;
            int index = 0;
            foreach (var ev in ee.EnumValues)
            {
                var strValue = ev.DataValue!;
                var i = index++;
                if (strValue != null)
                {
                    if (!Int32.TryParse(ev.DataValue, out i))
                        useStrings = true;
                }
                if (string.IsNullOrEmpty(strValue))
                    strValue = ev.Name;
                result[ev] = new EnumData(ev.Name, strValue, intValue: i);
            }
        }

        private void GenerateDbEntity(BusinessEntity entity, OutputFormatter o)
        {
            if (Strategy.Options.EnableGuid)
                o.AppendLine($"[Guid(\"{entity.Id}\")]");
            o.AppendLine(Strategy.GetDescriptionFromCaption(entity.Caption));
            string? baseClass = Strategy.Options.BaseClass;
            if (entity.PredcessorEntity is BusinessEntity pent)
                baseClass = Strategy.GetEntityClassName(pent);
            if (!String.IsNullOrEmpty(baseClass))
                baseClass = $" : {baseClass}";
            string abs = entity.IsTableAbstract ? "abstract " : "";
            o.AppendLine($"public {abs}class {Strategy.GetEntityClassName(entity)}{baseClass}");
            o.PushIndent("{");
            //TODO: complex types
            foreach (var dm in entity.Members)
                GenerateEntityMember(dm, o);
            foreach (var rel in GetAllRelationShips(entity))
                GenerateRelationShip(rel, o);
            o.Pop_Indent("}");
        }


        //association is general of
        // - composition (parent owns child) [diamond at parent side]
        // - aggregation (child can exist without parent) [empty diamond at parent side]
        // assiciation (reference) is just a link (arrow from referencing to referenced)
        // in EDM classes it is not well:
        // - composition (association called relation) diamond is at other side
        //      - composition should generate collection on parent, reference on child
        // - association (i.e. reference shown as arrow) should generate reference on referencing side

        record Relationship(string name, string type, bool isAggregation, string caption);
        private IEnumerable<Relationship> GetAllRelationShips(BusinessEntity entity)
        {
            foreach (var mr in entity.References)
            {
                var type = Strategy.GetNullableType(mr.AllowNull, Strategy.GetShortName(mr.TargetFullName));
                var name = Strategy.GetRefName(mr);
                yield return new Relationship(name, type, false, mr.Caption);
            }
            foreach (var aso in Association.GetLinksToTarget(entity))
            {
                if (aso.IsRelation)
                {
                    var type = Strategy.GetShortName(aso.TargetFullName);
                    var name = aso.RelationName;
                    if (String.IsNullOrEmpty(name))
                        name = Strategy.GetPluralName(aso.Source.Name);//pluralize only when not set
                    yield return new Relationship(name, type, isAggregation: true, aso.ReverseCaption);
                }
                else
                {
                    var type = Strategy.GetNullableType(aso.AllowNull, Strategy.GetShortName((aso as IReference).TargetFullName));
                    var name = Strategy.GetRefName(aso.CodeName);
                    yield return new Relationship(name, type, isAggregation: false, aso.Caption);
                }
            }
            foreach (var aso in Association.GetLinksToSource(entity))
            {
                if (aso.IsRelation)
                {
                    var type = Strategy.GetNullableType(aso.AllowNull, Strategy.GetShortName((aso as IReference).SourceFullName));
                    var name = Strategy.GetRefName(aso.Source.Name);
                    yield return new Relationship(name, type, isAggregation: false, aso.ReverseCaption);
                }
                else
                {
                    //generate collection on other side?
                    //var type = Strategy.GetShortName(aso.TargetFullName);
                    //yield return new Relationship(Strategy.GetPluralName(aso.RelationName), type, isAggregation: true, "// asocrev");
                }
            }
        }

        private void GenerateRelationShip(Relationship rel, OutputFormatter o)
        {
            o.AppendLine(Strategy.GetDescriptionFromCaption(rel.caption));
            if (rel.isAggregation)
            {
                var ctype = Strategy.GetCollectionType(rel.type, true);
                var ctor = Strategy.GetCollectionType(rel.type, false);
                o.AppendLine($"public {Strategy.GetVirtual()}{ctype} {rel.name} {{ get; }} = new {ctor}();");
            }
            else
            {
                if (Strategy.Options.EnableFKProps)
                {
                    var fkName = Strategy.GetFkName(rel.name);
                    o.AppendLine($"public {Strategy.GetFkType()} {fkName} {{ get; set; }}");
                }
                o.AppendLine($"public {Strategy.GetVirtual()}{rel.type} {rel.name} {{ get; set; }}");
            }
        }


        private void GenerateEntityMember(DataMember dm, OutputFormatter o)
        {
            o.AppendLine(Strategy.GetDescriptionFromCaption(dm.Caption));
            GeneratePropertyAttributes(dm, o);
            var type = Strategy.GetMemberType(dm);
            var s = $"public {type} {dm.Name} {{ get; set; }}";
            o.AppendLine(s);
        }

        private void GeneratePropertyAttributes(DataMember dm, OutputFormatter o)
        {
            //reason, why it is not in builder is thaht entity can contain some validations, etc 
            if (Strategy.Options.DisableNullableTypes)
            {
                if (!dm.AllowNull)
                    o.AppendLine("[Required]");
            }
            if (dm.DataType == DataTypesEnum.String)
            {
                //not needed, set unicode as default for your db
                //if (Strategy.Options.EnableUnicode)
                //    o.AppendLine("[Unicode]");
                if (dm.MaxLength != 0)
                {
                    var len = dm.MaxLength;
                    if (len < 1024)
                        o.AppendLine($"[MaxLength({len})]");
                    else
                        o.AppendLine($"[Column(TypeName = \"{Strategy.GetSqlType("VARCHAR(MAX)")}\")]");
                }
            }
            //date, datetime, double - [Precision(x,y)]
        }

        public void GenerateDbContextBuilder(OutputFormatter o, DataModel edm)
        {
            o.AppendLine("using Microsoft.EntityFrameworkCore;");
            o.AppendLine($"namespace {Strategy.Options.DefaultNamespace}");
            o.PushIndent("{");
            {
                o.AppendLine($"public partial class {Strategy.Options.DbClassName}");
                o.PushIndent("{");
                {
                    o.AppendLine("protected override void OnModelCreating(ModelBuilder modelBuilder)");
                    o.PushIndent("{");
                    {
                        o.AppendLine("base.OnModelCreating(modelBuilder);");
                        foreach (var entity in edm.Elements.OfType<BusinessEntity>())
                            GenerateEntityBuilder(entity, o, "modelBuilder");
                    }
                    o.Pop_Indent("}");
                }
                o.Pop_Indent("}");
            }
            o.Pop_Indent("}");
        }

        private void GenerateEntityBuilder(BusinessEntity entity, OutputFormatter o, string builderVar)
        {
            var eo = new OutputFormatter();
            foreach (var dm in entity.Members)
                GenerateMemberBuilder(dm, eo);
            foreach (var rel in GetAllRelationShips(entity))
                GenerateRelationShipBuilder(rel, eo);
            if (!String.IsNullOrEmpty(Strategy.Options.DiscriminatorName))
                eo.AppendLine($"eb.HasDiscriminator(e => e.{Strategy.Options.DiscriminatorName});");
            if (eo.IsEmpty) return;
            o.AppendLine($"{builderVar}.Entity<{Strategy.GetEntityClassName(entity)}>(eb =>");
            o.PushIndent("{");
            o.Append(eo);
            o.Pop_Indent("});");
        }

        private void GenerateRelationShipBuilder(Relationship rel, OutputFormatter o)
        {
            //o.AppendLine($"// {(rel.isAggregation ? "aggregation" : "ref")} {rel.name} : {rel.type}");
            if (rel.isAggregation)
                o.AppendLine($"eb.HasMany(x => x.{rel.name});");
            else
                o.AppendLine($"eb.HasOne(x => x.{rel.name});");
        }

        private void GenerateMemberBuilder(DataMember dm, OutputFormatter o)
        {
            return; //not used, but attributes 
            var po = new OutputFormatter();
            if (dm.DataType == DataTypesEnum.String)
            {
                if (dm.MaxLength > 1024)
                    po.AppendLine($".HasMaxLength   ColumnType(\"NVARCHAR(MAX)\")");
            }
            //.IsRequired() -> [Required] attribute or types like string?
            //.IsUnicode(false);
            //.HasPrecision(3,[scale]);
            //.UseCollation("SQL_Latin1_General_CP1_CI_AS");

            if (po.IsEmpty)
                return;
            o.AppendLine($"eb.Property(e => e.{dm.Name})");
            o.PushIndent();
            o.Append(po, ";");
            o.Pop_Indent();
        }
    }
}