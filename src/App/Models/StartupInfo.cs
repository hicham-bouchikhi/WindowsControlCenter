using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class StartupInfo
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("location")] public string Location { get; set; } = "";
    [JsonPropertyName("command")] public string Command { get; set; } = "";
    [JsonPropertyName("enabled")] public bool Enabled { get; set; }
}
