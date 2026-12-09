using EnvDTE;
using System;

namespace VSDevelo
{
    public static class DteExtensions
    {
        public const string TEXTDOCKIND = "TextDocument";
        public static TextDocument GetTextDocument(this Document doc)
        {
            return doc.Object(TEXTDOCKIND) as TextDocument;
        }
        public static bool TryGetTextDocument(this Document doc, out TextDocument textDocument)
        {
            textDocument = doc.GetTextDocument();
            return textDocument != null;
        }
        public static void SetText(this TextDocument doc, string text)
        {
            var startPoint = doc.StartPoint.CreateEditPoint();
            var endPoint = doc.EndPoint.CreateEditPoint();
            startPoint.ReplaceText(endPoint, text, (int)vsEPReplaceTextOptions.vsEPReplaceTextKeepMarkers);
        }

        public static string GetText(this TextDocument textDocument)
        {
            var editPoint = textDocument.StartPoint.CreateEditPoint();
            var text = editPoint.GetText(textDocument.EndPoint.CreateEditPoint());
            return text;
        }
        public static ProjectItem FindProjectItem(this ProjectItems items, Func<ProjectItem, bool> predicate)
        {
            if (items == null)
                return null;
            foreach (ProjectItem item in items)
            {
                if (predicate(item))
                    return item;
                var f = item.ProjectItems.FindProjectItem(predicate);
                if (f != null) return f;
            }
            return null;
        }

        public static void WithUndo(this DTE dte, string undoName, Action action)
        {
            bool undoWasOpen = dte.UndoContext.IsOpen;
            if (!undoWasOpen)
                dte.UndoContext.Open(undoName);
            try
            {
                action();
            }
            finally
            {
                if (!undoWasOpen)
                    dte.UndoContext.Close();
            }
        }
        public static void ReplaceSelection(this TextDocument textDoc, TextSelection s, string newText)
        {
            var start = textDoc.CreateEditPoint(s.TopPoint);
            var end = textDoc.CreateEditPoint(s.BottomPoint);
            start.Delete(end);
            start.Insert(newText);

        }
    }
}
