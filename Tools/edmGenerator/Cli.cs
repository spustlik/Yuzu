using edmGenerator;
using System.Runtime.Intrinsics.Arm;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using Yuzu.Common;
using Yuzu.Common.Json;

namespace EdmEFGenerator
{
    public class Cli : CliBase<CommandLine>
    {
        protected override Task Execute()
        {
            if (!string.IsNullOrEmpty(cmd.GenerateJsonSchema))
            {
                return GenerateJsonSchema();
            }
            var src = cmd.Source;
            if (String.IsNullOrEmpty(src))
                throw new ApplicationException("Specify source file or config as first command argument");
            if (!File.Exists(src))
                throw new ApplicationException($"Source {Path.GetFullPath(src)} doesn't exists");
            if (!Directory.Exists(cmd.TargetPath))
                throw new ApplicationException($"Target folder doesn't exits: {cmd.TargetPath}");
            var config = GetConfig(src);
            cmd.AssignSwitchesTo(config, remove: true);
            cmd.EnsureEmptySwitches();
            GenerateDatabase(config);
            return Task.CompletedTask;
        }

        private async Task GenerateJsonSchema()
        {
            var fn = Path.GetFullPath(cmd.GenerateJsonSchema);
            Console.WriteLine($"Generation json schema of config file to {fn}");
            var schema = JsonSchemaExporterEx.GetSchema<Config>();
            await schema.WriteToFileAsync(fn);
        }

        private Config GetConfig(string src)
        {
            if (Path.GetExtension(src) != ".edm")
            {
                //load from config
                var config = JsonSerializer.Deserialize<Config>(src);
                if (config == null)
                    throw new Exception($"Cannot load config from file {src}");
                return config;
            }
            else
            {
                var config = new Config();
                config.Model = [new ModelConfig() { FileName = src }];
                return config;
            }
        }

        private void GenerateDatabase(Config config)
        {
            var edmLoader = new EdmLoader();
            var models = config.Model.Select(m => new { FileName = m.FileName, Model = edmLoader.Load(m.FileName) }).ToArray();
            if (cmd.Verbose)
            {
                foreach (var m in models)
                    Console.WriteLine($"Loaded model from {m.FileName}");
            }
            bool setNs = string.IsNullOrEmpty(config.DefaultNamespace);
            var gen = new EFGenerator();
            gen.Strategy.Options = config;
            void eachEdm(Action<Aquasoft.DataModeler.EntityDataModel.DataModel> action)
            {
                foreach (var m in models)
                {
                    if (setNs)
                        gen.Strategy.Options.DefaultNamespace = m.Model.DefaultNamespace;
                    action(m.Model);
                }
            }

            {
                var o = new OutputFormatter();
                eachEdm(edm => gen.GenerateDbContext(o, edm));
                Save(o, Path.Combine(cmd.TargetPath, $"{gen.Strategy.Options.DbClassName}.Context.cs"));
            }
            {
                var o = new OutputFormatter();
                eachEdm(edm => gen.GenerateDbEntities(o, edm));
                Save(o, Path.Combine(cmd.TargetPath, $"{gen.Strategy.Options.DbClassName}.Entities.cs"));
            }
            {
                var o = new OutputFormatter();
                eachEdm(edm => gen.GenerateDbContextBuilder(o, edm));
                Save(o, Path.Combine(cmd.TargetPath, $"{gen.Strategy.Options.DbClassName}.Builder.cs"));
            }
        }

        private void Save(OutputFormatter o, string fn)
        {
            var s = o.GetText();
            File.WriteAllText(fn, s);
            if (cmd.Verbose)
                Console.WriteLine($"Generated {fn}, size: {s.Length}");
            else
                Console.WriteLine(fn);
        }

    }

}