using edmGenerator;
using System.Reflection;
using Yuzu.Common;

namespace EdmEFGenerator
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            try
            {
                var cmd = new CommandLineBase();
                cmd.ParseArgs(args);
                if(cmd.Help)
                {
                    ShowHelp();
                    Environment.Exit(0);
                }
                var src = cmd.Strings.FirstOrDefault();
                if (src == null || !File.Exists(src))
                    throw new Exception("Specify source file as first command argument");
                
                if(!cmd.Switches.TryGetValue("target", out var target))
                    target = Path.GetDirectoryName(src);
                cmd.Switches.TryGetValue("database", out var dbName);
                GenerateDatabase(src, target!, dbName);
            }
            catch (Exception e)
            {
                Console.WriteLine($"[Error]: {e.Message}");
                Console.WriteLine(e);
                ShowHelp();
                Environment.Exit(1);
            }
        }

        private static void ShowHelp()
        {
            var exe = Path.GetFileName((Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).Location);
            Console.WriteLine(@$"
{exe} source [...options]
source - source edm file
options:
/target:path - path of target files (or source folder will be used)
/database:className - name of files and class of database
".Trim());

        }

        private static void GenerateDatabase(string src, string targetPath, string? dbName)
        {
            var edm = new EdmLoader().Load(src);
            var gen = new EFGenerator(edm);
            if (dbName != null)
                gen.DbClassName = dbName;
            gen.Strategy.UseVirtualProps = true;
            gen.BaseClass = "Entity";
            {
                var o = new OutputFormatter();
                gen.GenerateDbContext(o);
                Save(o, Path.Combine(targetPath, $"{gen.DbClassName}.Context.cs"));
            }
            {
                var o = new OutputFormatter();
                gen.GenerateDbEntities(o);
                Save(o, Path.Combine(targetPath, $"{gen.DbClassName}.Entities.cs"));
            }
            {
                var o = new OutputFormatter();
                gen.GenerateDbContextBuilder(o);
                Save(o, Path.Combine(targetPath, $"{gen.DbClassName}.Builder.cs"));
            }
        }

        private static void Save(OutputFormatter o, string fn)
        {
            var s = o.GetText();
            File.WriteAllText(fn, s);
            Console.WriteLine($"Generated {fn}, size: {s.Length}");
        }
    }
}