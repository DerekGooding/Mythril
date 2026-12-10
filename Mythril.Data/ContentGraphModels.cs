using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mythril.Data;

public class FlexibleInEdgesConverter : JsonConverter<Dictionary<string, List<string>>>
{
    public override Dictionary<string, List<string>> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var result = new Dictionary<string, List<string>>();
        if (reader.TokenType != JsonTokenType.StartObject)
            return result;

        using var doc = JsonDocument.ParseValue(ref reader);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            var list = new List<string>();
            if (prop.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in prop.Value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var str = item.GetString();
                        if (str != null) list.Add(str);
                    }
                    else if (item.ValueKind == JsonValueKind.Object)
                    {
                        if (item.TryGetProperty("targetId", out var targetProp) && targetProp.ValueKind == JsonValueKind.String)
                        {
                            var targetId = targetProp.GetString();
                            if (targetId != null) list.Add(targetId);
                        }
                    }
                }
            }
            result[prop.Name] = list;
        }
        return result;
    }

    public override void Write(Utf8JsonWriter writer, Dictionary<string, List<string>> value, JsonSerializerOptions options)
        => JsonSerializer.Serialize(writer, value, options);
}

public class ContentNode
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("data")]
    public Dictionary<string, object> Data { get; set; } = [];

    [JsonPropertyName("in_edges")]
    [JsonConverter(typeof(FlexibleInEdgesConverter))]
    public Dictionary<string, List<string>> InEdges { get; set; } = [];

    [JsonPropertyName("out_edges")]
    public Dictionary<string, List<ContentEdge>> OutEdges { get; set; } = [];

    [JsonPropertyName("effects")]
    public List<EffectDefinition>? Effects { get; set; }
}

public class ContentEdge
{
    [JsonPropertyName("targetId")]
    public string TargetId { get; set; } = "";

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;
}

public class StatAugmentEntryDTO
{
    public string Stat { get; set; } = "";
    public int ModifierAtFull { get; set; } = 0;
}
