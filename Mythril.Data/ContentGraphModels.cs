using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mythril.Data;

/// <summary>Reads incoming edges, which may be plain ids instead of objects with a quantity.</summary>
public class FlexibleInEdgesConverter : JsonConverter<Dictionary<string, List<ContentEdge>>>
{
    public override Dictionary<string, List<ContentEdge>> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.EnumerateArray()
            .Select(e => e.ValueKind == JsonValueKind.String ? new ContentEdge { TargetId = e.GetString()! } : e.Deserialize<ContentEdge>()!)
            .ToList());
    }

    public override void Write(Utf8JsonWriter writer, Dictionary<string, List<ContentEdge>> value, JsonSerializerOptions options)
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

    /// <summary>Every name it had in a released version.</summary>
    [JsonPropertyName("former_names")]
    public List<string> FormerNames { get; set; } = [];

    [JsonPropertyName("data")]
    public Dictionary<string, object> Data { get; set; } = [];

    [JsonPropertyName("in_edges")]
    [JsonConverter(typeof(FlexibleInEdgesConverter))]
    public Dictionary<string, List<ContentEdge>> InEdges { get; set; } = [];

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
