using System.Text.Json;
using System.Text.Json.Serialization;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    WriteIndented = true)]
[JsonSerializable(typeof(ScriptResult))]
[JsonSerializable(typeof(ServiceInfo))]
[JsonSerializable(typeof(TaskInfo))]
[JsonSerializable(typeof(StartupInfo))]
[JsonSerializable(typeof(List<TweakDefinition>))]
[JsonSerializable(typeof(List<LedgerEntry>))]
internal partial class AppJsonContext : JsonSerializerContext;
