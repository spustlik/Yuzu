using EnvDTE;
using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using VSDevelo.Json;

namespace VSDevelo
{
    [Description("Generates classes from opened json document")]
    public class GenerateJsonClassesExtension
    {
        public string Extension => ".cs";

        public string Generate(DTE dte, string src, string srcFileName, string defaultNameSpace)
        {
            try
            {
                var gen = new JsonToClassesGenerator();
                var options = new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    AllowDuplicateProperties = true,
                    CommentHandling = JsonCommentHandling.Skip,
                };
                var json = JsonDocument.Parse(src, options);
                var o = new OutputFormatter();
                var s = gen.GetStruct(json, Path.GetFileNameWithoutExtension(srcFileName));
                gen.Analyze(s);
                gen.Generate(s, o, defaultNameSpace);
                return o.GetText();
            }
            catch (Exception ex)
            {
                return $"/* ERROR:\n{ex}*/";
            }

        }

    }
}
