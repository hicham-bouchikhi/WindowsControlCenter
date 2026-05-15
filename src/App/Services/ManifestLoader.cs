using System.Text.Json;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

public class ManifestLoader
{
    static readonly HashSet<string> ValidHives =
    [
        "HKCU", "HKEY_CURRENT_USER",
        "HKLM", "HKEY_LOCAL_MACHINE",
        "HKCR", "HKEY_CLASSES_ROOT",
        "HKU", "HKEY_USERS",
        "HKCC", "HKEY_CURRENT_CONFIG"
    ];

    static readonly HashSet<string> ValidTypes =
    [
        "DWORD", "QWORD", "SZ", "STRING", "EXPAND_SZ", "MULTI_SZ", "BINARY", "KEY", "DELETE"
    ];

    static readonly HashSet<string> NumericTypes = ["DWORD", "QWORD"];

    public async Task<List<TweakDefinition>> LoadTweaksAsync()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Manifest", "tweaks.json");
        await using var stream = File.OpenRead(path);
        var tweaks = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.ListTweakDefinition) ?? [];
        foreach (var t in tweaks)
            t.ValidationErrors = ValidateTweak(t);
        return tweaks;
    }

    static List<string> ValidateTweak(TweakDefinition tweak)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(tweak.Id))
            errors.Add("missing id");
        if (string.IsNullOrWhiteSpace(tweak.Name))
            errors.Add("missing name");
        if (tweak.Registry.Count == 0)
            errors.Add("no registry entries");
        for (int i = 0; i < tweak.Registry.Count; i++)
        {
            var prefix = $"registry[{i}]";
            var r = tweak.Registry[i];
            if (string.IsNullOrWhiteSpace(r.Path))
            {
                errors.Add($"{prefix}: missing path");
                continue;
            }
            var parts = r.Path.Split('\\', 2);
            if (parts.Length < 2 || !ValidHives.Contains(parts[0].ToUpperInvariant()))
                errors.Add($"{prefix}: invalid hive in path '{r.Path}'");
            var typeUpper = r.Type?.ToUpperInvariant() ?? "";
            if (!ValidTypes.Contains(typeUpper))
                errors.Add($"{prefix}: unknown type '{r.Type}'");
            if (typeUpper != "KEY" && string.IsNullOrWhiteSpace(r.Name))
                errors.Add($"{prefix}: missing value name");
            if (NumericTypes.Contains(typeUpper))
            {
                if (!int.TryParse(r.Value, out _))
                    errors.Add($"{prefix}: DWORD value '{r.Value}' is not a valid integer");
                if (r.OffValue is not null && !int.TryParse(r.OffValue, out _))
                    errors.Add($"{prefix}: DWORD offValue '{r.OffValue}' is not a valid integer");
            }
        }
        return errors;
    }
}
