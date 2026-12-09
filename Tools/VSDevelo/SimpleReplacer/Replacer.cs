using EnvDTE;
using System;
using System.Linq;

namespace VSDevelo.SimpleReplacer
{
    public class Replacer
    {
        private bool ProcessText_Example(string input, out string output)
        {
            //do whatever you want, if only selection 
            output = input.Replace("foo", "bar");
            //if whole document allowed, parse lines
            var lines = input.Split('\n').ToList();
            for (var i = 0; i < lines.Count; i++)
            {
                lines[i] = lines[i].Replace(":smile", ":-)");
            }
            output = String.Join("\n", lines);
            return true; //false if you dont want to replaceoriginal text with new one
        }
        private bool ProcessText(string input, out string output)
        {
            return ProcessText_Example(input, out output);
        }
        public void Run(DTE dte)
        {
            if (dte.ActiveDocument == null)
                return;
            var selection = dte.ActiveDocument.Selection as EnvDTE.TextSelection;
            if (selection == null)
            {
                //return;
                //if no selection, use whole document
                if (!dte.ActiveDocument.TryGetTextDocument(out var textDocument))
                    return;
                if (!ProcessText(textDocument.GetText(), out var s))
                    return;
                textDocument.SetText(s);
                return;
            }
            else
            {
                if (!ProcessText(selection.Text, out var s))
                    return;
                selection.Cut();
                selection.Text = s;
            }
        }

    }
}
