using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

public class ElevatedScriptRunner
{
    public async Task<ScriptResult> RunAsync(
        string scriptPath,
        IReadOnlyList<string>? extraArgs = null,
        CancellationToken ct = default)
    {
        var exe = Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("Could not resolve current process path.");

        var outputFile = Path.Combine(Path.GetTempPath(), $"wcc-script-{Guid.NewGuid():N}.json");

        var sb = new System.Text.StringBuilder();
        sb.Append($"--run-script \"{scriptPath}\" --script-output \"{outputFile}\"");
        if (extraArgs is not null && extraArgs.Count > 0)
        {
            sb.Append(" --");
            foreach (var a in extraArgs)
                sb.Append(a.Contains(' ') ? $" \"{a}\"" : $" {a}");
        }

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = sb.ToString(),
            UseShellExecute = true,
            Verb = "runas",
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null)
                return ScriptResult.Error("Elevation", "Could not start elevated process.");
            await proc.WaitForExitAsync(ct);

            if (proc.ExitCode != 0)
                return ScriptResult.Error("Elevation", $"Elevated process exited with code {proc.ExitCode}.");

            if (!File.Exists(outputFile))
                return ScriptResult.Error("Elevation", "Elevated process did not produce output.");

            var json = await File.ReadAllTextAsync(outputFile, ct);
            return JsonSerializer.Deserialize(json, AppJsonContext.Default.ScriptResult)
                ?? ScriptResult.Error("Elevation", "Could not parse elevated output.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // 1223 = ERROR_CANCELLED, the user clicked No on the UAC prompt
            return ScriptResult.Error("Cancelled", "UAC prompt was declined.");
        }
        catch (Win32Exception ex)
        {
            return ScriptResult.Error("Elevation", $"Could not elevate: {ex.Message}");
        }
        finally
        {
            try { if (File.Exists(outputFile)) File.Delete(outputFile); } catch { }
        }
    }
}
