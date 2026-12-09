using EnvDTE;
using EnvDTE80;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Windows;

namespace VSDevelo
{
    [Description("act as snippet but with input on line(s) and more options")]
    public class ExSnippetExtension
    {
        public void Run(DTE dte)
        {
            try
            {
                if (dte == null) throw new Exception($"DTE is null");
                var doc = dte.ActiveDocument;
                if (doc == null) throw new Exception($"Open some document");
                if (!doc.TryGetTextDocument(out var textDoc)) throw new Exception($"Cannot get TextDocument");
                var s = doc.Selection as TextSelection;
                if (s == null) throw new Exception($"Selection is null");
                if (s.IsEmpty)
                    s.SelectLine();
                var text = s.Text;
                if (String.IsNullOrWhiteSpace(text))
                {
                    throw new Exception(
@"Enter some snippet text in the form of:
{snip}:options(comma separated)

dbtomodel:Entity[:Model]");
                }
                var replaced = GetReplacedText(text);
                dte.WithUndo("ExSnippet", () =>
                {
                    textDoc.ReplaceSelection(s, replaced);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ex.Message}\n{ex}", "Error from Extension", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetReplacedText(string text)
        {
            var lines = text.Split('\n');
            var result = new List<string>();
            foreach (var line in lines)
            {
                var (s, prepend) = GetStart(line);
                var snippet = ParsedSnippet(s);
                if (snippet == null)
                {
                    result.Add(line);
                    continue;
                }
                var replace = prepend + snippet.GetResult();
                result.AddRange(replace.Split('\n'));
            }
            return String.Join("\n", result);
        }

        private LineSnippet ParsedSnippet(string line)
        {
            var parts = line.TrimEnd().Split(':');
            var name = parts[0].ToLowerInvariant();
            parts = parts.Skip(1).ToArray();
            if (String.IsNullOrEmpty(name))
                return null;
            if (name == "dbtomodel" || name == "dbm")
            {
                return new EntityToModelSnippet(parts);
            }
            throw new Exception($"Unknown snippet {name}");
        }

        private static (string s, string prepend) GetStart(string line)
        {
            var start = line
                .Select((c, i) => new { c, i })
                .Where(x => !Char.IsWhiteSpace(x.c))
                .Select(x => x.i)
                .FirstOrDefault();
            var prepend = line.Substring(0, start);
            if (line.Trim().StartsWith("//"))
            {
                prepend = line + "\n" + prepend; //let comment there
                start += 2;
            }
            line = line.Substring(start);
            return (line, prepend);
        }
    }

    abstract class LineSnippet
    {
        public string Name { get; }
        public LineSnippet()
        {
            Name = this.GetType().Name;
        }
        public abstract string GetResult();
    }
    class EntityToModelSnippet : LineSnippet
    {
        private string dbClass;
        private string modelClass;
        private string methodName;
        private string methodImplName;

        public EntityToModelSnippet(string[] parts)
        {
            if (parts.Length < 1)
                throw new Exception($"{Name} needs parameter with Entity class");
            dbClass = parts[0];
            if (parts.Length > 1)
                modelClass = parts[1];
            else
                modelClass = $"{dbClass}Model";
            if (parts.Length > 2)
                methodName = parts[2];
            else
                methodName = $"To{modelClass}";
            if (parts.Length > 3)
                methodImplName = parts[3];
            else
                methodImplName = $"{methodName}Implementation";
        }

        public override string GetResult()
        {
            return $@"[Expandable(nameof({methodImplName}))]
public static {modelClass} {methodName}(this {dbClass} entity) => entity == null ? null : {methodImplName}().Compile()(entity);
        
private static Expression<Func<{dbClass},{modelClass}>> {methodImplName}()
{{
    return s => new {modelClass}()
    {{

    }};
}}
";
        }
    }
}
