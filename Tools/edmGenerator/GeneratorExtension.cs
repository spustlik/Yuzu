using System.ComponentModel;

namespace edmGenerator
{
    /// to use from solution extensions, not working, .net core?, DTE?,
    /// multiple files!
    public class GeneratorExtension
    {
        public string Extension => ".txt";
        [Description("EDM database generator")]
        public string Generate(object dte, string input)
        {
            return "#this is some generated content";
        }

    }
}
