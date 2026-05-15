using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class ScriptResult
{
    [JsonPropertyName("status")] public string Status { get; set; } = "info";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";
    [JsonPropertyName("details")] public List<string> Details { get; set; } = [];
    [JsonPropertyName("plannedChanges")] public List<PlannedChange>? PlannedChanges { get; set; }
    [JsonPropertyName("services")] public List<ServiceInfo>? Services { get; set; }
    [JsonPropertyName("tasks")] public List<TaskInfo>? Tasks { get; set; }
    [JsonPropertyName("startup")] public List<StartupInfo>? Startup { get; set; }

    public static ScriptResult Error(string title, string message) =>
        new() { Status = "fail", Title = title, Summary = message };
}
