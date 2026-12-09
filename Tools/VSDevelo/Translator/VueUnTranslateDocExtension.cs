using EnvDTE;
using System.ComponentModel;
using System.IO;
using System.Windows;

namespace VSDevelo.Translator
{
    [Description("VUE: Reversed translate ($t -> $ttt) of current document")]
    public class VueUnTranslateDocExtension
    {
        [Description("Remove module name")]
        public bool Argument { get; set; } = true;
        public void Run(DTE dte, object package)
        {
            ProcessDocument(dte.ActiveDocument);
        }

        public void ProcessDocument(EnvDTE.Document doc, bool noSelection = false)
        {
            var t = new VueTranslator();
            var data = GetI18nText(doc.DTE);
            if (data == null)
            {
                MessageBox.Show($"18n.csv not found", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            t.LoadCsv(data);
            var module = VueTranslateDocExtension.GetModuleName(doc.FullName);
            var selection = doc.Selection as EnvDTE.TextSelection;
            if (!noSelection && selection != null && !selection.IsEmpty)
            {
                //search only in selection
                var s = t.T_Replace(selection.Text, module, clearModule: Argument);
                selection.Cut(); //or selection.Delete();
                selection.Text = s;
                ProcessResult(doc.DTE, t, s, "selection");
            }
            else
            {
                //search whole doc
                var textDocument = doc.GetTextDocument();
                string text = textDocument.GetText();
                var s = t.T_Replace(text, module, clearModule: Argument);
                textDocument.SetText(s);
                ProcessResult(doc.DTE, t, s, $"document {Path.GetFileName(doc.FullName)}");
            }
        }

        private string GetI18nText(DTE dte)
        {
            var csvItem = VueTranslateDocExtension.GetCsvItem(dte);
            if (csvItem == null)
                return null;
            var s = File.ReadAllText(csvItem.FileNames[1]);
            return s;
        }

        public static void ProcessResult(DTE dte, VueTranslator trans, string s, string src)
        {
            var txt = $"{trans.Count_ttt} $t() converted to $ttt() in {src} (length={s.Length}).";
            if (trans.Count_ttt == 0)
            {
                MessageBox.Show($"{txt}\nNo localization string detected.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            MessageBox.Show($"{txt}", "Information", MessageBoxButton.OK, MessageBoxImage.Information);

        }
    }
}