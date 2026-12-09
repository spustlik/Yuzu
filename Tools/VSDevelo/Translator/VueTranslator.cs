using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace VSDevelo.Translator
{

    //todo: if not english text, translate it using AI (warn!, key is created from en text)
    //todo: try to find in common

    public partial class VueTranslator
    {
        static readonly Regex regex_TranslateFilter = new Regex(@"\'(?<key>([^\'])+)\'\s*\|\s*translate");
        static readonly Regex regex_TTT = new Regex(@"\$ttt\(('|"")((?<module>\S+)\.)?(?<key>\S*)('|""),\s*('|"")(?<en>[^|]+)\|(?<cz>[^'^""]+)('|"")");
        public int Count_ttt { get; private set; } = 0;
        public int Count_translate { get; private set; } = 0;
        //only for reverse
        public int Count_notFound { get; private set; } = 0;
        public List<TranslateData> Translations = new List<TranslateData>();
        public void Clear()
        {
            Count_ttt = 0;
            Count_translate = 0;
            Count_notFound = 0;
            Translations.Clear();
        }
        public int TranslateFilter_Check(string txt)
        {
            var c = regex_TranslateFilter.Matches(txt).Count;
            Count_translate += c;
            return c;
        }
        public string TranslateFilter_Replace(string txt)
        {
            var r = regex_TranslateFilter.Replace(txt, (match) =>
            {
                Count_translate++;
                var key = match.Groups["key"].Value;
                return Replace_Translate(key);
            });
            return r;
        }
        public int TTT_Check(string txt, string module)
        {
            var c = 0;
            foreach (Match match in regex_TTT.Matches(txt))
            {
                c++;
                var data = GetDataFromMatch(match, module);
                AddTranslation(data);
            }
            Count_ttt += c;
            return c;
        }
        public string TTT_Replace(string txt, string module)
        {
            //$ttt(['"][module.]key['"],['"]text en|text cz['"]
            // missing closing brace to allow custom data parameter
            var r = regex_TTT.Replace(txt, (match) =>
            {
                Count_ttt++;
                var data = GetDataFromMatch(match, module);
                AddTranslation(data);
                return Replace_TTT(data);
            });
            return r;
        }
        static readonly Regex regex_T = new Regex(@"\$t\(('|"")((?<module>\S+)\.)?(?<key>\S*)('|"")");
        public string T_Replace(string txt, string module, bool clearModule)
        {
            //$t('module.key'[, ...)
            //to $ttt('{module}.{key}, 'text en|text cz'[, ...)
            var r = regex_T.Replace(txt, (match) =>
            {
                Count_ttt++;
                var data = FindTranslate(match, module);
                if (data == null)
                {
                    Count_notFound++;
                    return match.Value;
                }
                return Replace_T(data, clearModule);
            });
            return r;
        }

        private string Replace_T(TranslateData data, bool clearModule)
        {
            var name = data.Key;
            if (!clearModule)
                name = data.Module + "." + name;
            Func<string, string> escapeJs = (s) => s.Replace("'", "''").Replace("\n", "\\n");
            return $"$ttt('{name}', '{escapeJs(data.EN)}|{escapeJs(data.CZ)}'";
        }

        private TranslateData FindTranslate(Match m, string inmodule)
        {
            var module = m.Groups["module"].Value;
            var key = m.Groups["key"].Value;
            return Translations.FirstOrDefault(x => x.Module == module && x.Key == key);
        }

        public void AddTranslation(TranslateData data, bool replace = true)
        {
            var found = Translations.FindIndex(x => x.Module == data.Module && x.Key == data.Key);
            if (found < 0)
            {
                Translations.Add(data);
                return;
            }
            if (replace)
                Translations[found] = data;
            return;
        }

        private string Replace_Translate(string key)
        {
            return $"$t('{key}')";
        }

        private TranslateData GetDataFromMatch(Match m, string defaultModuleName)
        {
            if (m == null || !m.Success)
                return null;

            var result = new TranslateData()
            {
                Module = m.Groups["module"].Value,
                Key = m.Groups["key"].Value,
                //todo: unescape
                CZ = m.Groups["cz"].Value,
                EN = m.Groups["en"].Value,
            };
            if (string.IsNullOrEmpty(result.Module))
                result.Module = defaultModuleName;
            if (string.IsNullOrEmpty(result.Key))
                result.Key = GenerateKeyFromEN(result.EN);
            return result;
        }

        private string Replace_TTT(TranslateData data)
        {
            return $"$t('{data.Module}.{data.Key}'"; // )
        }

        private string GenerateKeyFromEN(string enText)
        {
            if (string.IsNullOrEmpty(enText)) return "--empty";
            var key = "";
            for (int i = 0; i < enText.Length; i++)
            {
                var c = enText[i];
                if (Char.IsLetter(c) || Char.IsDigit(c))
                {
                    key += c;
                    continue;
                }
                key = key.TrimEnd('_') + '_';
            }
            key = key.TrimEnd('_');
            return key.Substring(0, 1).ToLower() + key.Substring(1, Math.Min(key.Length - 1, 25));
        }


        public void LoadCsv(string csvText)
        {
            Clear();
            var csv = CsvParser.Parse(csvText).Skip(1).ToArray();
            var data = csv.Select(line => TranslateData.ParseCsvLine(line));
            Translations.AddRange(data);
        }
        public string UpdateCsv(string csvText)
        {
            var csv = CsvParser.Parse(csvText).ToList();
            var header = csv.First();
            csv.RemoveAt(0);
            var lines = Translations
                .Select(t => t.GetCsvLine())
                .Concat(csv)
                .GroupBy(x => x[0] + '.' + x[1])
                .OrderBy(g => g.Key)
                .Select(g => g.First())
                .ToList();
            lines.Insert(0, header);
            return CsvParser.Write(lines);
        }
    }
}
