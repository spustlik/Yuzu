using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;

namespace Yuzu.Common.Json
{
    public static class JsonSchemaExporterEx
    {
        public static System.Text.Json.Nodes.JsonNode GetSchema<T>()
        {
            var exporterOptions = new JsonSchemaExporterOptions
            {
                TransformSchemaNode = TransformSchemaNode
            };
            var schema = JsonSerializerOptions.Default.GetJsonSchemaAsNode(typeof(T), exporterOptions);
            return schema;
        }

        private static JsonNode TransformSchemaNode(JsonSchemaExporterContext context, JsonNode schema)
        {
            // Získání atributů z vlastnosti, nebo ze samotného typu
            var attributeProvider = context.PropertyInfo is not null
                ? context.PropertyInfo.AttributeProvider
                : context.TypeInfo.Type;

            var descriptionAttr = attributeProvider?
                .GetCustomAttributes(inherit: true)
                .OfType<DescriptionAttribute>()
                .FirstOrDefault();

            if (descriptionAttr is not null && schema is JsonObject jObj)
            {
                jObj.Insert(0, "description", descriptionAttr.Description);
            }
            return schema;
        }
    }
}
