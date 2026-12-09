using Yuzu.Common.Csv;

namespace Yuzu.Tests
{
    [TestClass]
    public sealed class TestCsv
    {
        [TestMethod]
        public void TestCsvSimple()
        {
            var csv = new CsvFile();
            //csv.
        }

        [TestMethod]
        public void TestCsvTyped()
        {
            var csv = CsvFileTyped.FromClass<TestCsvClass>();
            //var csv = new CsvFileTyped<TestCsvRecord>(() => new TestCsvRecord());
            TestCsvClass[] data = [
                new ("a", 1, new DateTime(2000, 1, 1), false ),
                new ("B", 2, new DateTime(2000, 12, 31, 10, 11, 12), false ),
                ];
            var csvR = csv.WriteString(data);
            var dataR = csv.ReadString(
                $"name;number;dateTime;isEnabled\n" +
                $"a;1;2000-01-01 00:00:00;false\n" +
                $"Q;42;2022-12-31T01:02:03;true\n");
        }

        public record TestCsvRecord(string name, int number, DateTime dateTime, bool isEnabled);
        public class TestCsvClass
        {
            public TestCsvClass()
            {
                
            }
            public TestCsvClass(string name, int number, DateTime dateTime, bool isEnabled)
            {
                Name = name;
                Number = number;
                DateTime = dateTime;
                IsEnabled = isEnabled;
            }

            public string Name { get; set; }
            public int Number { get; set; }
            public DateTime DateTime { get; set; }
            public bool IsEnabled { get; set; }
        }
    }
}
