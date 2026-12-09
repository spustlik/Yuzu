using EnvDTE;
using System.ComponentModel;
using System.IO;
using VSDevelo.Translator;

namespace VSDevelo.StudioActions
{
    public class ActionsGenExtension
    {
        private const string DEFAULT_FILE = "src/uiservices/actions.xml";

        [Description("Studio: generates actions")]
        public void Run(DTE dte)
        {
            var document = GetActionsDocument(dte);
            var gen = new ActionsGenerator();
            var model = gen.LoadModel(document.GetTextDocument().GetText());
            var s = gen.Generate(model);
            var resultFile = Path.ChangeExtension(document.FullName, ".ts");
            File.WriteAllText(resultFile, s);
            var resultItem = document.ProjectItem.ContainingProject.ProjectItems.FindProjectItem(item => item.FileNames[1] == resultFile);
            if (resultItem == null)
                document.ProjectItem.ProjectItems.AddFromFile(resultFile);
            if (resultItem.Document == null)
                dte.Documents.Open(resultItem.FileNames[1]).Activate();
            else
                resultItem.Document.Activate();

            //XML is not updated properly, there is no way to preserve all whitespaces between attributes, comments, etc.
            //var xdoc = model.Element.Document;
            //xdoc.Save(document.FullName);
            VueTranslateDocExtension.UpdateCSVProjectItem(dte, gen.Translator, activate:false);
        }

        private Document GetActionsDocument(DTE dte)
        {
            //if current document!=xml, open default
            if (Path.GetExtension(dte.ActiveDocument?.FullName) == ".xml")
                return dte.ActiveDocument;
            var actionsItem = VueTranslateDocExtension.FindProjectItem(dte, VueTranslateDocExtension.WEB_PROJECT, DEFAULT_FILE);
            if (actionsItem.Document != null)
                return actionsItem.Document;
            var doc = dte.Documents.Open(actionsItem.FileNames[1]);
            return doc;
        }
    }
}
