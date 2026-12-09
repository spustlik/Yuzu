using Aquasoft.DataModeler.EntityDataModel;
using edmGenerator;

namespace EdmEFGenerator
{
    public class EFGenerator
    {
        private readonly DataModel edm;
        private string UseNamespace => edm.DefaultNamespace;
        public string? BaseClass { get; set; } = null;
        public string DbClassName { get; set; } = "Database";

        public GeneratorStrategy Strategy { get; }
        public EFGenerator(DataModel edm)
        {
            this.edm = edm;
            Strategy = new GeneratorStrategy(edm.DefaultNamespace);
        }


        public void GenerateDbContext(OutputFormatter o)
        {
            o.AppendLine("using Microsoft.EntityFrameworkCore;");
            o.AppendLine($"namespace {UseNamespace}");
            o.PushIndent("{");
            {
                o.AppendLine($"public partial class {DbClassName}");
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

        public void GenerateDbEntities(OutputFormatter o)
        {
            o.AppendLine("using System.ComponentModel.DataAnnotations;");
            //o.AppendLine("using System.ComponentModel.DataAnnotations.Schema;");
            o.AppendLine($"namespace {UseNamespace}");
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
            o.AppendLine($"public enum {Strategy.GetEnumName(ee)}");
            o.PushIndent("{");
            GetEnumData(ee, out var useStrings, out var data);
            foreach (var ev in ee.EnumValues)
            {
                //todo:ev.DataValue s string - what to generate for DB?
                if (!String.IsNullOrEmpty(ev.Caption))
                    o.AppendLine($"//{ev.Caption}");
                var s = $"{ev.Name}";
                if (useStrings)
                    o.AppendLine($"//[EnumValue(\"{data[ev].str}\")]");
                else
                    s += $" = {data[ev].ind}";
                o.AppendLine($"{s},");
            }
            o.Pop_Indent("}");
        }

        record EnumData(string str, int ind);
        private void GetEnumData(EnumEntity ee, out bool useStrings, out Dictionary<EnumValue, EnumData> result)
        {
            useStrings = false;
            result = new Dictionary<EnumValue, EnumData>();
            if (ee.EnumValues.Count == 0)
                return;
            int index = 0;
            foreach (var ev in ee.EnumValues)
            {
                var val = ev.DataValue!;
                var i = index++;
                if (val != null)
                {
                    if (!Int32.TryParse(ev.DataValue, out i))
                        useStrings = true;
                }
                result[ev] = new EnumData(val ?? ev.Name, ind: i);
            }
        }

        private void GenerateDbEntity(BusinessEntity entity, OutputFormatter o)
        {
            string? baseClass = BaseClass;
            if (entity.PredcessorEntity is BusinessEntity pent)
                baseClass = Strategy.GetEntityClassName(pent);
            if (!String.IsNullOrEmpty(baseClass))
                baseClass = $" : {baseClass}";
            string abs = entity.IsTableAbstract ? "abstract" : "";
            o.AppendLine($"public {abs}class {Strategy.GetEntityClassName(entity)}{baseClass}");
            o.PushIndent("{");
            //TODO: complex types
            foreach (var dm in entity.Members)
                GenerateEntityMember(dm, o);
            foreach (var rel in GetAllRelationShips(entity))
            {
                GenerateRelationShip(rel, o);
            }
            /*
            foreach (var mr in entity.References) //there is also reversed .Reference
                GenerateEntityReference(mr, o);
            foreach (var aso in Association.GetLinksToTarget(entity))
                GenerateEntityTarget(aso, o);
            foreach (var aso in Association.GetLinksToSource(entity))
                GenerateEntitySource(aso, o);
            */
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

        record Relationship(string name, string type, bool isAggregation);
        private IEnumerable<Relationship> GetAllRelationShips(BusinessEntity entity)
        {
            foreach (var mr in entity.References)
            {
                var type = Strategy.GetNullableType(mr.AllowNull, Strategy.GetShortName(mr.TargetFullName));
                var name = Strategy.GetRefName(mr);
                yield return new Relationship(name, type, false);
            }
            foreach (var aso in Association.GetLinksToTarget(entity))
            {
                if (aso.IsRelation)
                {
                    var type = Strategy.GetShortName(aso.TargetFullName);
                    var name = aso.RelationName;
                    if (String.IsNullOrEmpty(name))
                        name = Strategy.GetPluralName(aso.Source.Name);//pluralize only when not set
                    yield return new Relationship(name, type, isAggregation: true);
                }
                else
                {
                    var type = Strategy.GetNullableType(aso.AllowNull, Strategy.GetShortName((aso as IReference).TargetFullName));
                    var name = Strategy.GetRefName(aso.CodeName);
                    yield return new Relationship(name, type, isAggregation: false);
                }
            }
            foreach (var aso in Association.GetLinksToSource(entity))
            {
                if (aso.IsRelation)
                {
                    var type = Strategy.GetNullableType(aso.AllowNull, Strategy.GetShortName((aso as IReference).SourceFullName));
                    var name = Strategy.GetRefName(aso.Source.Name);
                    yield return new Relationship(name, type, isAggregation: false);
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
            if (rel.isAggregation)
            {
                var ctype = Strategy.GetCollectionType(rel.type, true);
                var ctor = Strategy.GetCollectionType(rel.type, false);
                o.AppendLine($"public {Strategy.GetVirtual()}{ctype} {rel.name} {{ get; }} = new {ctor}();");
            }
            else
            {
                if (Strategy.GenerateFKProps)
                {
                    var fkName = Strategy.GetFkName(rel.name);
                    o.AppendLine($"public {Strategy.GetFkType()} {fkName} {{ get; set; }}");
                }
                o.AppendLine($"public {Strategy.GetVirtual()}{rel.type} {rel.name} {{ get; set; }}");
            }
        }


        private void GenerateEntityMember(DataMember dm, OutputFormatter o)
        {
            GeneratePropertyAttributes(dm, o);
            var type = Strategy.GetNullableType(dm.AllowNull, dm.GetRealDataType(fullName: false));
            var s = $"public {type} {dm.Name} {{ get; set; }}";
            o.AppendLine(s);
        }

        private void GeneratePropertyAttributes(DataMember dm, OutputFormatter o)
        {
            //reason, why it is not in builder is thaht entity can contain some validations, etc 
            if (Strategy.DisableNullableTypes)
            {
                if (!dm.AllowNull)
                    o.AppendLine("[Required]");
            }
            if (dm.DataType == DataTypesEnum.String)
            {
                if (dm.MaxLength != 0)
                {
                    var len = dm.MaxLength;
                    if (len < 1024)
                        o.AppendLine($"[MaxLength({len})]");
                }
            }
            //date, datetime, double - [Precision(x,y)]
        }

        public void GenerateDbContextBuilder(OutputFormatter o)
        {
            o.AppendLine("using Microsoft.EntityFrameworkCore;");
            o.AppendLine($"namespace {UseNamespace}");
            o.PushIndent("{");
            {
                o.AppendLine($"public partial class {DbClassName}");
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
            var po = new OutputFormatter();
            if (dm.DataType == DataTypesEnum.String)
            {
                if (dm.MaxLength > 1024)
                    po.AppendLine($".HasColumnType(\"NVARCHAR(MAX)\")");
            }
            //.IsUnicode(false);
            //.HasPrecision(3);
            //.IsRequired();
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