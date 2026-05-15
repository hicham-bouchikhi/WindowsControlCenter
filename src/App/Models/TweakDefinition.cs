using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class TweakDefinition
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("requiresAdmin")] public bool RequiresAdmin { get; set; }
    [JsonPropertyName("requiresRestart")] public bool RequiresRestart { get; set; }
    [JsonPropertyName("warning")] public string? Warning { get; set; }
    [JsonPropertyName("registry")] public List<RegistryChange> Registry { get; set; } = [];

    [JsonIgnore]
    public bool CanToggleOff => Registry.All(r => r.OffValue is not null);

    [JsonIgnore]
    public List<string> ValidationErrors { get; set; } = [];
}

public class RegistryChange
{
    [JsonPropertyName("path")] public string Path { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "DWORD";
    [JsonPropertyName("value")] public string Value { get; set; } = "";
    [JsonPropertyName("offValue")] public string? OffValue { get; set; }
}
