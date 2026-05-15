using System.Diagnostics;
using System.Text;
using System.Text.Json;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

public class ScriptRunner
{
    static readonly string ScriptsRoot = Path.Combine(AppContext.BaseDirectory, "Scripts");
    static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    readonly Dictionary<string, (DateTime Time, ScriptResult Result)> _cache = new();
    readonly Lock _cacheLock = new();

    public async Task<ScriptResult> RunAsync(
        string relativePath,
        bool dryRun = false,
        IReadOnlyList<string>? extraArgs = null,
        bool useCache = false,
        CancellationToken ct = default)
    {
        // Caching only makes sense for parameterless reads. Anything with args is a targeted query or mutation, and dry-run previews are always fresh.
        var cacheable = useCache && !dryRun && (extraArgs is null || extraArgs.Count == 0);
        if (cacheable)
        {
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(relativePath, out var hit) && DateTime.UtcNow - hit.Time < CacheTtl)
                    return hit.Result;
            }
        }
        var fullPath = Path.Combine(ScriptsRoot, relativePath);
        if (!File.Exists(fullPath))
            return ScriptResult.Error("Script not found", fullPath);

        var args = new StringBuilder("-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"")
            .Append(fullPath).Append('"');
        if (dryRun) args.Append(" -DryRun");
        if (extraArgs is not null)
            foreach (var a in extraArgs)
                args.Append(a.Contains(' ') ? $" \"{a}\"" : $" {a}");

        var psi = new ProcessStartInfo
        {
            FileName = ResolvePwsh(),
            Arguments = args.ToString(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null)
                return ScriptResult.Error("Failed to start", "Process.Start returned null");

            var stdout = await proc.StandardOutput.ReadToEndAsync(ct);
            var stderr = await proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct);

            var result = ExtractJson(stdout) ?? new ScriptResult
            {
                Status = proc.ExitCode == 0 ? "warn" : "fail",
                Title = Path.GetFileNameWithoutExtension(relativePath),
                Summary = proc.ExitCode == 0 ? "No JSON returned" : $"Exited {proc.ExitCode}",
                Details = { stdout, stderr }
            };

            if (cacheable)
            {
                lock (_cacheLock) _cache[relativePath] = (DateTime.UtcNow, result);
            }
            return result;
        }
        catch (Exception ex)
        {
            return ScriptResult.Error("Script runner exception", ex.Message);
        }
    }

    static ScriptResult? ExtractJson(string stdout)
    {
        var lines = stdout.Split('\n');
        for (var i = lines.Length - 1; i >= 0; i--)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || line[0] != '{') continue;
            try { return JsonSerializer.Deserialize(line, AppJsonContext.Default.ScriptResult); }
            catch (JsonException) { }
        }

        var trimmed = stdout.Trim();
        if (trimmed.StartsWith('{'))
        {
            try { return JsonSerializer.Deserialize(trimmed, AppJsonContext.Default.ScriptResult); }
            catch (JsonException) { }
        }
        return null;
    }

    static string ResolvePwsh()
    {
        string[] candidates =
        [
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\PowerShell\7\pwsh.exe"),
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles(x86)%\PowerShell\7\pwsh.exe"),
            "pwsh.exe",
            "powershell.exe"
        ];
        foreach (var c in candidates)
            if (File.Exists(c)) return c;
        return "powershell.exe";
    }
}
