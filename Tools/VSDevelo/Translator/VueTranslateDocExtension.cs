using EnvDTE;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;

namespace VSDevelo.Translator
{
    /// <summary>
    /// Replaces $t('module.key') to $t('module.key') 
    /// If some text is selected, only selection is processed
    /// module can be ommited
    /// 
    /// also "$t('module.key')" is replaced by $t('module.key')
    /// </summary>
    [Description("VUE: Translate current document or selection")]
    public class VueTranslateDocExtension
    {
        public const string WEB_PROJECT = "SimCreator.Web";

        public void Run(DTE dte, object package)
        {
            ProcessDocument(dte.ActiveDocument);
        }

        public static void ProcessDocument(EnvDTE.Document doc, bool noSelection = false)
        {
            var t = new VueTranslator();
            var module = GetModuleName(doc.FullName);
            var selection = doc.Selection as EnvDTE.TextSelection;
            if (!noSelection && selection != null && !selection.IsEmpty)
            {
                //search only in selection
                var s = t.TTT_Replace(selection.Text, module);
                s = t.TranslateFilter_Replace(s);
                selection.Cut(); //or selection.Delete();
                selection.Text = s;
                ProcessResult(doc.DTE, t, s, "selection");
            }
            else
            {
                //search whole doc
                var textDocument = doc.GetTextDocument();
                string text = textDocument.GetText();

                var s = t.TTT_Replace(text, module);
                s = t.TranslateFilter_Replace(s);
                textDocument.SetText(s);
                ProcessResult(doc.DTE, t, s, $"document {System.IO.Path.GetFileName(doc.FullName)}");
            }
        }

        public static string GetModuleName(string filePath)
        {
            return System.IO.Path.GetFileNameWithoutExtension(filePath);
        }

        public static void ProcessResult(DTE dte, VueTranslator trans, string s, string src)
        {
            var txt = $"{trans.Count_translate} | translate, {trans.Count_ttt} $ttt() found in {src} (length={s.Length}).";
            if (trans.Translations.Count == 0)
            {
                MessageBox.Show($"{txt}\nNo localization string detected.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            UpdateCSVProjectItem(dte, trans);
        }

        public static bool UpdateCSVProjectItem(DTE dte, VueTranslator trans, bool activate = true)
        {
            var csvItem = GetCsvItem(dte);
            if (csvItem == null)
            {
                if (MessageBox.Show($"18n.csv not found. Do you want to copy CSV to clipboard?", "Question", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return false;
                var csv = CsvParser.Write(trans.Translations.Select(t => t.GetCsvLine()));
                Clipboard.SetText(csv);
                return false;
            }
            var doc = csvItem.Document;
            if (doc == null)
                doc = dte.Documents.Open(csvItem.FileNames[1]);
            if (activate)
                doc.Activate();
            UpdateCSVInDocument(doc, trans);
            return true;
        }

        public static ProjectItem GetCsvItem(DTE dte)
        {
            return FindProjectItem(dte, WEB_PROJECT, "src/assets/i18n.csv");
        }

        public static void UpdateCSVInDocument(Document doc, VueTranslator trans)
        {
            var textDocument = doc.GetTextDocument();
            var s = textDocument.GetText();
            var text = trans.UpdateCsv(s);
            if (s != text)
                textDocument.SetText(text);
            //doc.Save();
        }

        public static ProjectItem FindProjectItem(DTE dte, string projectName, string path)
        {
            var project = FindProjectByName(dte, projectName);
            var item = FindRec(project.ProjectItems, path.Split('/'));
            return item;
        }

        private static ProjectItem FindRec(ProjectItems list, string[] path)
        {
            var x = list.Item(path.First());
            if (x == null)
                return null;
            if (path.Length == 1)
                return x;
            return FindRec(x.ProjectItems, path.Skip(1).ToArray());
        }

        public static void ProcessProject(Project project)
        {
            var toCheck = new List<DocumentWrapper>();
            ProcessProjectItemsRec(project.ProjectItems, (item) =>
            {
                if (item.FileCount == 0 || item.Kind != EnvDTE.Constants.vsProjectItemKindPhysicalFile)
                    return;
                var ext = Path.GetExtension(item.FileNames[1]).ToLowerInvariant();
                if (ext != ".ts" && ext != ".vue")
                    return;
                var doc = GetDocumentWrapper(item);
                toCheck.Add(doc);
            });
            var t = new VueTranslator();
            var toTranslate = new List<DocumentWrapper>();
            foreach (var item in toCheck)
            {
                var module = GetModuleName(item.FileName);
                var c = t.TTT_Check(item.Text, module);
                c = c + t.TranslateFilter_Check(item.Text);
                if (c <= 0)
                    continue;
                toTranslate.Add(item);
            }
            if (toTranslate.Count == 0)
            {
                MessageBox.Show($"No translations found in {toCheck.Count} files.", "Done", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show($"{t.Count_ttt} ttt translations and {t.Count_translate} translate filters\n" +
                $"Found in {toTranslate.Count} (of {toCheck.Count}) files.\n" +
                $"Do you want to process them?",
                $"{toTranslate.Count} file(s) to change found", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            t.Clear();
            foreach (var item in toTranslate)
            {
                var module = GetModuleName(item.FileName);
                var s = t.TTT_Replace(item.Text, module);
                s = t.TranslateFilter_Replace(s);
                item.SetText(s);
            }

            UpdateCSVProjectItem(project.DTE, t);
            MessageBox.Show($"{t.Count_ttt} ttt translations and {t.Count_translate} filters processed\n" +
                $"In {toTranslate.Count} (of {toCheck.Count}) files.",
                $"Done", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        class DocumentWrapper
        {
            public string FileName { get; set; }
            public Func<string> GetText { get; set; }
            private string _text;
            public string Text => _text ?? (_text = GetText());
            public Action<string> SetText { get; set; }
        }
        private static DocumentWrapper GetDocumentWrapper(ProjectItem item)
        {
            if (item.IsOpen && item.Document != null)
            {
                if (item.Document.TryGetTextDocument(out var doc))
                {
                    return new DocumentWrapper()
                    {
                        FileName = item.Document.FullName,
                        GetText = () => doc.GetText(),
                        SetText = (value) => doc.SetText(value)
                    };
                }
            }
            return new DocumentWrapper()
            {
                FileName = item.FileNames[0],
                GetText = () => File.ReadAllText(item.FileNames[1]),
                SetText = (value) => File.WriteAllText(item.FileNames[1], value)
            };
        }

        private static void ProcessProjectItemsRec(ProjectItems list, Action<ProjectItem> action)
        {
            foreach (ProjectItem item in list)
            {
                action(item);
                if (item.ProjectItems != null && item.ProjectItems.Count > 0)
                {
                    ProcessProjectItemsRec(item.ProjectItems, action);
                }
            }
        }

        public static Project FindProjectByName(DTE dte, string name)
        {
            return dte.Solution.Projects.OfType<Project>().FirstOrDefault(p => p.Name == name);
        }
    }
}