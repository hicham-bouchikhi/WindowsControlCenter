using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class TaskInfo
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("taskPath")] public string TaskPath { get; set; } = "";
    [JsonPropertyName("state")] public string State { get; set; } = "";
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("lastRunTime")] public string? LastRunTime { get; set; }
}
