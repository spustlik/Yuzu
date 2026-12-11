using System.Text.Json;
using System.Text.Json.Nodes;

namespace Yuzu.Common.Json
{
    public static class JsonExtemsions
    {
        public static async Task WriteToFileAsync(this JsonNode node, string fn)
        {
            var json = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(fn, json);
        }

    }
}
