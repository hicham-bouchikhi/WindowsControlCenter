using System.ComponentModel;
using System.Diagnostics;

namespace WindowsControlCenter.Services;

public class ElevatedRelaunch
{
    public async Task<ElevatedResult> ApplyTweakAsync(string tweakId, bool turningOn, CancellationToken ct = default)
    {
        var exe = Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("Could not resolve current process path.");

        var args = $"--apply-tweak \"{tweakId}\"" + (turningOn ? "" : " --off");

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = args,
            UseShellExecute = true,
            Verb = "runas",
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null) return ElevatedResult.LaunchFailed;
            await proc.WaitForExitAsync(ct);
            return proc.ExitCode == 0 ? ElevatedResult.Applied : ElevatedResult.Failed;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // 1223 = ERROR_CANCELLED, the user clicked No on the UAC prompt
            return ElevatedResult.Cancelled;
        }
        catch (Win32Exception)
        {
            return ElevatedResult.LaunchFailed;
        }
    }
}

public enum ElevatedResult
{
    Applied,
    Failed,
    Cancelled,
    LaunchFailed
}
