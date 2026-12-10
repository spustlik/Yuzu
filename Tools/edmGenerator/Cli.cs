using edmGenerator;
using Yuzu.Common;

namespace EdmEFGenerator
{
    public class Cli : CliBase<CommandLine>
    {
        protected override Task Execute()
        {
            var src = cmd.Source;
            if (src == null || !File.Exists(src))
                throw new ApplicationException("Specify source file as first command argument");
            if (!Directory.Exists(cmd.TargetPath))
                throw new ApplicationException($"Target folder doesn't exits: {cmd.TargetPath}");
            GenerateDatabase();
            return Task.CompletedTask;
        }

        private void GenerateDatabase()
        {
            var edm = new EdmLoader().Load(cmd.Source);
            var gen = new EFGenerator(edm);
            if (cmd.Database != null)
                gen.DbClassName = cmd.Database;
            gen.BaseClass = "Entity";
            if (cmd.BaseClass != null)
                gen.BaseClass = cmd.BaseClass;
            gen.Strategy.UseVirtualProps = true;
            {
                var o = new OutputFormatter();
                gen.GenerateDbContext(o);
                Save(o, Path.Combine(cmd.TargetPath, $"{gen.DbClassName}.Context.cs"));
            }
            {
                var o = new OutputFormatter();
                gen.GenerateDbEntities(o);
                Save(o, Path.Combine(cmd.TargetPath, $"{gen.DbClassName}.Entities.cs"));
            }
            {
                var o = new OutputFormatter();
                gen.GenerateDbContextBuilder(o);
                Save(o, Path.Combine(cmd.TargetPath, $"{gen.DbClassName}.Builder.cs"));
            }
        }

        private void Save(OutputFormatter o, string fn)
        {
            var s = o.GetText();
            File.WriteAllText(fn, s);
            if(cmd.Verbose)
                Console.WriteLine($"Generated {fn}, size: {s.Length}");
            else
                Console.WriteLine(fn);
        }

        protected override void DoShowHelp(string exe)
        {
            Console.WriteLine(@$"
{exe} source [...options]
source - source edm file
options:
/target:path - path of target files (or source folder will be used)
/database:className - name of files and class of database
/baseclass:className - base class of all objects/entities
/verbose - verbose output
".Trim());
        }
    }

}