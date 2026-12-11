using System.ComponentModel;
using System.Runtime.Intrinsics.Arm;

namespace edmGenerator
{
    public class StrategyOptions
    {
        [Description("replace namespaces set in EDM")]
        public string DefaultNamespace { get; set; } //copied from edm if not set
        [Description("name of property used as discriminator for entities")]
        public string DiscriminatorName { get; set; }
        [Description("base class of all objects/entities")]
        public string BaseClass { get; set; } = "Entity";
        [Description("Name of files and class of database context")]
        public string DbClassName { get; set; } = "Database";

        [Description("Nullable properties will not be generated with '?' and [Required] attribute will be used")]
        public bool DisableNullableTypes { get; set; } = false;
        [Description("Foreign key entities will not be virtual (lazy load)")]
        public bool DisableVirtualProps { get; set; } = false;
        [Description("Referenced entities should begin with Ref prefix")]
        public bool EnableRefFK { get; set; } = false;
        [Description("Enables generation of foreign key properties")]
        public bool EnableFKProps { get; set; } = false;
        [Description("Disables context set names as plurals")]
        public bool DisablePlurals { get; set; } = false;
        [Description("Generate [Guid(...)] attribute for each entity, usable for Discriminator")]
        public bool EnableGuid { get; set; } = false;
        [Description("Generate string properties as NVARCHAR. Be sure to enable Unicode for all entities in code.")]
        public bool EnableUnicode { get; set; } = false;
        [Description("Generate [Description] attribute from captions")]
        public bool EnableDescription { get; set; } = false;
    }

    public class Config : StrategyOptions
    {
        [Description("Array of models to generate")]
        public ModelConfig[] Model { get; set; }
    }

    public class ModelConfig
    {
        [Description("File name of model")]
        public string FileName { get; set; }
    }
}
