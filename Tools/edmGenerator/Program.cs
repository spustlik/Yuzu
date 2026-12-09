using edmGenerator;

namespace EdmEFGenerator
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            try
            {
                var src = args.FirstOrDefault();
                if (src == null || !File.Exists(src))
                    throw new Exception("Specify source file as first command argument");
                var ns = args.Skip(1).FirstOrDefault();
                var target = Path.GetDirectoryName(src);
                GenerateDatabase(src, target!);
            }
            catch (Exception e)
            {
                Console.WriteLine($"[Error]: {e.Message}");
                Console.WriteLine(e);
            }
        }

        private static void GenerateDatabase(string src, string targetPath)
        {
            var edm = new EdmLoader().Load(src);
            var gen = new EFGenerator(edm);
            gen.Strategy.UseVirtualProps = true;
            gen.BaseClass = "Entity";
            {
                var o = new OutputFormatter();
                gen.GenerateDbContext(o);
                Save(o, Path.Combine(targetPath, "Database.Context.cs"));
            }
            {
                var o = new OutputFormatter();
                gen.GenerateDbEntities(o);
                Save(o, Path.Combine(targetPath, "Database.Entities.cs"));
            }
            {
                var o = new OutputFormatter();
                gen.GenerateDbContextBuilder(o);
                Save(o, Path.Combine(targetPath, "Database.Builder.cs"));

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