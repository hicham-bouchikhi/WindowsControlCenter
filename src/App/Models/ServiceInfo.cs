using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class ServiceInfo
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("displayName")] public string DisplayName { get; set; } = "";
    [JsonPropertyName("state")] public string State { get; set; } = "";
    [JsonPropertyName("startType")] public string StartType { get; set; } = "";
    [JsonPropertyName("description")] public string? Description { get; set; }
}
