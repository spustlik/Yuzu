using EnvDTE;
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;

namespace VSDevelo
{
    [Description("Generates public json property from json doc in format \"property\" : type. Use selected lines or just cursor")]
    public class GenerateJsonExtension
    {
        [Description("Use nullable types")]
        public bool Argument { get; set; } = false;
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
                var replaced = Replace(text);
                dte.WithUndo("JSON to property", () =>
                {
                    textDoc.ReplaceSelection(s, replaced);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\n" + ex, "Error from Extension", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private string Replace(string text)
        {
            var lines = text.Split('\n');
            var replaced = lines.Select(line => ReplaceLine(line)).Where(l => l != null).ToArray();
            return String.Join("\n", replaced);
        }

        enum State
        {
            prefix,
            name,
            typePrefix,
            type,
            suffix
        }
        public string ReplaceLine(string line)
        {
            if (line == null || line.Length == 0)
                return line;
            var i = 0;
            var state = State.prefix;
            string prefix = "";
            string name = "";
            string type = "";
            string suffix = null;
            while (i < line.Length)
            {
                var ch = line[i];
                //if is used to go to next state
                if (state == State.prefix)
                {
                    if (Char.IsWhiteSpace(ch))
                        prefix += ch;
                    else
                        state = State.name;
                }
                if (state == State.name)
                {
                    if (ch != ':')
                        name += ch;
                    else
                        state = State.typePrefix;
                }
                if (state == State.typePrefix)
                {
                    if (ch != ':' && !Char.IsWhiteSpace(ch))
                        state = State.type;
                }
                if (state == State.type)
                {
                    if (ch != '/' && ch != ',' && !Char.IsWhiteSpace(ch))
                        type += ch;
                    else
                        state = State.suffix;
                }
                if (state == State.suffix)
                {
                    suffix += ch;
                }
                i++;
            }
            if (name.StartsWith("{"))
                name = name.Substring(1);
            if (suffix.Trim().StartsWith("}"))
                suffix = suffix.Substring(suffix.IndexOf("}") + 1);
            if (suffix.Trim().StartsWith(","))
                suffix = suffix.Substring(suffix.IndexOf(",") + 1);
            name = Unquote(name);
            if (String.IsNullOrEmpty(name)) return null;
            type = Unquote(type).TrimEnd('?');
            var n = Argument ? "?" : "";
            return $"{prefix}[JsonPropertyName(\"{name}\")] public {type}{n} {GetIdent(name)} {{get;set;}}{suffix}";
        }


        private string GetIdent(string name)
        {
            name = name.Substring(0, 1).ToUpperInvariant() + name.Substring(1);
            return name;
        }

        private string Unquote(string s)
        {
            return s.TrimStart('"').TrimEnd('"');
        }
    }
}
