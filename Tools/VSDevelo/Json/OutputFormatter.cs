using System.Collections.Generic;

namespace VSDevelo.Json
{
    public class OutputFormatter
    {
        private List<string> _lines = new List<string>();
        public bool IsEmpty => _lines.Count == 0;
        public string GetText() => string.Join("\n", _lines);
        private int _indent = 0;
        const int INDENT_SIZE = 4;
        public void PushIndent(string s = null)
        {
            if (s != null)
                AppendLine(s);
            _indent++;
        }
        public void Pop_Indent(string s = null)
        {
            _indent--;
            if (s != null)
                AppendLine(s);
        }

        public void AppendLine(string v)
        {
            v = new string(' ', _indent * INDENT_SIZE) + v;
            _lines.Add(v.TrimEnd());
        }
        public void Append(OutputFormatter fmt, string appendToLastLine = null)
        {
            for (int i = 0; i < fmt._lines.Count; i++)
            {
                var line = fmt._lines[i];
                if (i == fmt._lines.Count - 1 && appendToLastLine!=null)
                    line += appendToLastLine;
                AppendLine(line);
            }
        }

    }
}