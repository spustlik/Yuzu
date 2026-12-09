using System.Collections.Generic;
using System.Xml.Serialization;
namespace VSDevelo.StudioActions
{
    [XmlRoot("actions", Namespace = "uri:skilldevelo.com/studio/actions")]
    public class ActionsModel
    {
        [XmlAttribute("class")]
        public string ClassName { get; set; }

        [XmlElement("group")]
        public List<GroupItem> Groups { get; set; }

        [XmlElement("action")]
        public List<ActionItem> Actions { get; set; }
    }

    public class GroupItem
    {
        [XmlAttribute("id")]
        public string Id { get; set; }
        [XmlAttribute("caption")]
        public string Caption { get; set; }
        [XmlAttribute("ico")]
        public string Ico { get; set; }
        [XmlAttribute("description")]
        public string Description { get; set; }
        [XmlAttribute("defaultHidden")]
        public bool DefaultHidden { get; set; }
    }


    public class ActionItem
    {
        [XmlAttribute("id")]
        public string Id { get; set; }

        [XmlAttribute("name")]
        public string Name { get; set; }

        [XmlAttribute("parentName")]
        public string ParentName { get; set; }

        [XmlAttribute("caption")]
        public string Caption { get; set; }

        [XmlAttribute("ico")]
        public string Ico { get; set; }

        [XmlAttribute("description")]
        public string Description { get; set; }

        [XmlAttribute("shortcut")]
        public string ShortCut { get; set; }

        [XmlAttribute("groups")]
        public string Groups { get; set; }

        [XmlAttribute("defaultHidden")]
        public bool DefaultHidden { get; set; }

    }

}
