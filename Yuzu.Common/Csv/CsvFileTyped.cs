using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;

namespace Yuzu.Common.Csv
{
    public static class CsvFileTyped
    {
        public static CsvFileTyped<T> FromClass<T>() where T : class,new()
        {
            return new CsvFileTyped<T>(() => new T());
        }
    }

    public class CsvFileTyped<T> : CsvFile
    {
        private Dictionary<string, ColumnMap<T>> _map;
        private readonly Func<T> objectFactory;

        public CsvFileTyped(Func<T> objectFactory)
        {
            _map = ColumnMapCache.GetMap<T>(p => GetConverter(p));
            this.objectFactory = objectFactory;
        }
        private string[] GetHeader() => _map.Keys.ToArray();
        protected virtual ColumnConverter GetConverter(PropertyInfo p)
        {
            if (p.PropertyType == typeof(bool))
                return ColumnConverter.From(str => ReadBool(str), (b) => WriteBool(b));
            if (p.PropertyType == typeof(DateTime))
                return ColumnConverter.From(s => ReadDateTime(s), (dt) => WriteDateTime(dt));
            if (p.PropertyType == typeof(ulong))
                return ColumnConverter.From(s => ReadUlong(s), n => WriteUlong(n));
            return default;
        }


        protected virtual T ColsToObj(string[] cols, string[] header)
        {
            var r = objectFactory();
            for (int i = 0; i < header.Length; i++)
            {
                var h = header[i];
                var v = cols[i];
                if (!_map.TryGetValue(h, out var map))
                    map.SetValue(r, v);
            }
            return r;
        }
        protected virtual string[] ObjToCols(T item)
        {
            var cols = new string[_map.Count];
            for (var i = 0; i < _map.Count; i++)
            {
                var pair = _map.ElementAt(i);
                var v = pair.Value.GetValue(item);
                cols[i] = v;
            }
            return cols;
        }

        public List<T> Read(TextReader reader, bool skipHeaderCheck = false)
        {
            var lines = base.Read(reader, out var header);
            if (!skipHeaderCheck)
            {
                var objHeader = GetHeader();
                if (!Enumerable.SequenceEqual(objHeader.OrderBy(x => x), header.OrderBy(x => x)))
                {
                    throw new FormatException($"Invalid header for object {typeof(T).Name}: needed:{string.Join(",", objHeader)}, got {string.Join(",", header)}");
                }
            }
            var result = new List<T>();
            result.AddRange(lines.Select(line => ColsToObj(line, header)));
            return result;
        }
        public List<T> ReadFile(string fn)
        {
            using var reader = new StreamReader(fn);
            return Read(reader);
        }
        public List<T> ReadString(string csvContent)
        {
            using var reader = new StringReader(csvContent);
            return Read(reader);
        }

        public void Write(TextWriter writer, IEnumerable<T> data, bool omitHeader = false)
        {
            if (!omitHeader)
            {
                WriteLineParts(writer, GetHeader());
            }
            foreach (var item in data)
            {
                var cols = ObjToCols(item);
                WriteLineParts(writer, cols);
            }
        }

        public void WriteFile(string fn, IEnumerable<T> data)
        {
            using var writer = new StreamWriter(fn);
            Write(writer, data);
        }
        public string WriteString(IEnumerable<T> data)
        {
            using var writer = new StringWriter();
            Write(writer, data);
            writer.Flush();
            return writer.ToString();
        }
    }
}
