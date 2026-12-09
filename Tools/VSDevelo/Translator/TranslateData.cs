using System;

namespace VSDevelo.Translator
{
    public class TranslateData
    {
        public string Module { get; set; }
        public string Key { get; set; }
        public string CZ { get; set; }
        public string EN { get; set; }
        public string[] GetCsvLine()
        {
            Func<string, string> qq = (s) => s.Contains("\n") ? ("\"" + s + "\"") : s;
            return new[] { Module, Key, qq(CZ), qq(EN) };
        }
        public static TranslateData ParseCsvLine(string[] line)
        {
            if (line.Length != 4)
                throw new ArgumentException($"CSV should have 4 columns, but have {line.Length}: {line}");
            Func<string, string> unq = (s) => s.Trim('"');
            return new TranslateData() { Module = line[0], Key = line[1], CZ = unq(line[2]), EN = unq(line[3]) };
        }


    }
}
