using System.Globalization;

namespace Yuzu.Common.Csv
{
    public class CsvFile
    {
        protected string SEPARATOR = ";";
        protected string QUOTE = "\"";
        protected string WriteQuoted(string s) => $"{QUOTE}{s}{QUOTE}";
        protected string ReadQuoted(string s) => s.StartsWith(QUOTE) && s.EndsWith(QUOTE) ? s.Substring(1, s.Length - 2) : s;

        protected string DTFORMAT = "yyyy-MM-dd HH:mm:ss";
        protected string WriteDateTime(DateTime dt) => WriteQuoted(dt.ToString(DTFORMAT, CultureInfo.InvariantCulture));
        protected DateTime ReadDateTime(string s)
        {
            if (DateTime.TryParseExact(s, DTFORMAT, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowLeadingWhite |
                DateTimeStyles.AllowTrailingWhite |
                DateTimeStyles.AllowWhiteSpaces |
                DateTimeStyles.AllowInnerWhite,
                out var dt))
                return dt;
            return DateTime.Parse(s);
        }

        protected string WriteUlong(ulong v) => v.ToString();
        protected ulong ReadUlong(string s) => ulong.Parse(s);
        protected string WriteBool(bool v) => v.ToString();
        protected bool ReadBool(string s)
        {
            if (s == "0") return false;
            if (s == "1") return true;
            return bool.Parse(s);
        }

        protected string[] ReadLineParts(string line)
        {
            return line.Split(SEPARATOR).Select(p => ReadQuoted(p)).ToArray();
        }

        public List<string[]> Read(TextReader reader, out string[] header)
        {
            var headerLine = reader.ReadLine();
            if (string.IsNullOrEmpty(headerLine))
                throw new FormatException($"Invalid file, missing header");
            header = headerLine.Split(SEPARATOR);
            var result = new List<string[]>();
            while (true)
            {
                var line = reader.ReadLine();
                if (line == null) break;
                result.Add(ReadLineParts(line));
            }
            return result;
        }

        public void Write(TextWriter writer, IEnumerable<string[]> lines, string[] header = null!, bool quoteCols = true)
        {
            if (header != null)
                WriteLineParts(writer, header, quoteCols);
            foreach (var line in lines)
            {
                WriteLineParts(writer, line, quoteCols);
            }
        }
        protected void WriteLineParts(TextWriter writer, string[] cols, bool quoteCols = true)
        {
            if (quoteCols)
                cols = cols.Select(c => WriteQuoted(c)).ToArray();
            writer.WriteLine(String.Join(SEPARATOR, cols));
        }

    }
}
