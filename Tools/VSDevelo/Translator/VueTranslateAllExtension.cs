using EnvDTE;
using System.ComponentModel;

namespace VSDevelo.Translator
{

    [Description("VUE: Translate all documents")]
    public class VueTranslateAllExtension
    {
        public void Run(DTE dte, object package)
        {
            var proj = VueTranslateDocExtension.FindProjectByName(dte, VueTranslateDocExtension.WEB_PROJECT);
            VueTranslateDocExtension.ProcessProject(proj);
        }
    }
}