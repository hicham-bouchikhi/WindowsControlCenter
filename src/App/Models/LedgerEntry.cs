using System.Text.Json.Serialization;

namespace WindowsControlCenter.Models;

public class LedgerEntry
{
    [JsonPropertyName("tweakId")] public string TweakId { get; set; } = "";
    [JsonPropertyName("appliedAt")] public DateTime AppliedAt { get; set; }
    [JsonPropertyName("backupPath")] public string BackupPath { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "applied";
}
