using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace VSDevelo.Translator
{
    public static class CsvParser
    {
        public static string Write(IEnumerable<string[]> lines)
        {
            var sb = new StringBuilder();
            foreach (var line in lines)
            {
                var s = string.Join(";", line.Select(c => WriteCell(c)));
                if (!String.IsNullOrEmpty(s))
                    sb.AppendLine(s);
            }
            return sb.ToString();
        }

        static char[] specialChars = new[] { '\n', '"', '\r', '\t' };
        private static string WriteCell(string cell)
        {
            if (!cell.Any(c => specialChars.Contains(c)))
                return cell;
            return $"\"{cell.Replace("\"", "\"\"")}\"";
        }

        public static IEnumerable<string[]> Parse(string s)
        {
            var i = 0;
            var cells = new List<string>();
            var cell = "";
            while (i < s.Length)
            {
                var c = s[i++];
                switch (c)
                {
                    case ';':
                        cells.Add(cell);
                        cell = null;
                        break;
                    case '"':
                        while (i < s.Length)
                        {
                            c = s[i++];
                            if (c == '"')
                            {
                                if (s.Skip(i).FirstOrDefault() == '"')
                                    i++;
                                else
                                    break;
                            }
                            cell += c;
                        }
                        break;
                    case '\r':
                    case '\n':
                        if (cell != null)
                            cells.Add(cell);
                        if (cells.Count > 0)
                            yield return cells.ToArray();
                        cells.Clear();
                        cell = null;
                        break;
                    default:
                        cell += c;
                        break;
                }
            }
        }
    }
}
