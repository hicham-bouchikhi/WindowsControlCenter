using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class PlannedChange
{
    [JsonPropertyName("kind")] public string Kind { get; set; } = "";
    [JsonPropertyName("target")] public string Target { get; set; } = "";
    [JsonPropertyName("action")] public string Action { get; set; } = "";
    [JsonPropertyName("current")] public string? Current { get; set; }
    [JsonPropertyName("next")] public string? Next { get; set; }
}
