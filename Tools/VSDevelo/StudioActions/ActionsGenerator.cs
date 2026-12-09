using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using VSDevelo.Translator;

namespace VSDevelo.StudioActions
{
    public class ActionsGenerator
    {
        public ActionsModel LoadModel(string xmlContent)
        {
            using (var rd = new StringReader(xmlContent))
            {
                var ser = new XmlSerializer(typeof(ActionsModel));
                return ser.Deserialize(rd) as ActionsModel;
            }
        }

        public string I18nmodule { get; set; }
        public VueTranslator Translator { get; } = new VueTranslator();
        public string Generate(ActionsModel model)
        {
            if (String.IsNullOrEmpty(I18nmodule))
                I18nmodule = model.ClassName;
            return $@"/** generated using {GetType().FullName} on {DateTime.Now} **/
import {{ createAction, createGroup, registerActionClass, registerActionGroupClass }} from '@/uiservices/ActionManager';

{GenerateActionsClass(model)}
{GenerateGroupsClass(model)}
let registered = false;
if (!registered) {{
	registerActionClass({model.ClassName});
    registerActionGroupClass({model.ClassName}_groups);
}}";
        }

        private string GenerateGroupsClass(ActionsModel model)
        {
            var cls = model.ClassName + "_groups";
            return $@"export const {cls} = new class {{
{ident(GenerateGroups(model))}
}}
";
        }
        private IEnumerable<string> GenerateGroups(ActionsModel model)
        {
            foreach (var g in model.Groups)
            {
                var actions = model.Actions.Where(a => a.Groups.Split(',').Contains(g.Id)).ToArray();
                //var actionIds = String.Join(", ", actions.Select(a => qq(GetNormalizedId(a))));
                yield return $@"{g.Id} = createGroup('{g.Id}', {i18n(g.Caption, g.Id, "g{0}Title")}, '{GetNormalizedIcon(g.Ico)}', {i18n(g.Description, g.Id, "g{0}Descr")}, {genBool(g.DefaultHidden)})";
            }
        }
        private string GenerateActionsClass(ActionsModel model)
        {
            return $@"export const {model.ClassName} = new class {{
{ident(GenerateGroupedActions(model))}
}}
";
        }

        private IEnumerable<string> GenerateGroupedActions(ActionsModel model)
        {
            var groups = model.Actions.GroupBy(x => x.ParentName).ToArray();
            foreach (var group in groups)
            {
                yield return
$@"{group.Key} = new class {{
{ident(GenerateActions(group))}
}}";
            }
        }

        private IEnumerable<string> GenerateActions(IEnumerable<ActionItem> actions)
        {
            foreach (var a in actions)
            {
                if (a.Name == null) //update for generator
                    a.Name = MakeIdent(a.Caption.Split('|')[0]);
                var id = GetNormalizedId(a);
                yield return $@"{a.Name} = createAction('{id}', {i18n(a.Caption, GetNormalizedId(a), "a{0}Title")}, '{GetNormalizedIcon(a.Ico)}', {i18n(a.Description, GetNormalizedId(a), "a{0}Descr")}, {qq(a.ShortCut)}, {genBool(a.DefaultHidden)}, ['{a.Groups}'])";
            }
        }

        private string ident(IEnumerable<string> lines)
        {
            var ids = new string(' ', 4);
            var data = lines.SelectMany(line => line.Split('\n')).ToArray();
            return String.Join("\n", data.Select(line => ids + line));
        }
        private string i18n(string s, string id, string keyFormat)
        {
            if (String.IsNullOrEmpty(s)) return "''";
            var key = String.Format(keyFormat, id);
            var parts = s.Split('|');
            Translator.AddTranslation(new TranslateData()
            {
                Key = key,
                Module = I18nmodule,
                EN = parts[0],
                CZ = parts[1]
            }, replace: true);
            return $"'{I18nmodule}.{key}'";
            //return $"$t('{I18nmodule}.{key}')";
            //return $"$ttt('','{s}')";
        }
        private string qq(string s)
        {
            if (String.IsNullOrEmpty(s))
                return "undefined";
            return $"'{s}'";
        }
        private string genBool(bool value)
        {
            return value ? "true" : "false";
        }
        private string GetNormalizedIcon(string ico)
        {
            if (!ico.StartsWith("mdi "))
                ico = "mdi " + ico;
            return ico;
        }

        private string MakeIdent(string v)
        {
            v = v.Trim().Replace(" ", "_");
            v = v.Substring(0, 1).ToUpper() + v.Substring(1);
            if (v.Length > 16) v = v.Substring(0, 16);
            return v;
        }
        private string GetNormalizedId(ActionItem a)
        {
            if (!Guid.TryParse(a.Id, out var guid))
                throw new Exception($"Invalid guid in @id: {a.Id}");
            return guid.GetHashCode().ToString("X8").ToUpperInvariant();
        }
    }
}