using System.Text;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Health", SortOrder = 10)]
public class HealthViewModel(ScriptRunner runner) : CheckTilePageViewModel(runner,
[
    ("Health/windows-version.ps1", "Windows version"),
    ("Health/activation.ps1", "Activation"),
    ("Health/secure-boot.ps1", "Secure Boot"),
    ("Health/tpm.ps1", "TPM"),
    ("Health/defender.ps1", "Defender"),
    ("Health/bitlocker.ps1", "BitLocker"),
    ("Health/updates.ps1", "Windows Update"),
    ("Health/disk-health.ps1", "Disk health"),
    ("Health/pending-reboot.ps1", "Pending reboot"),
    ("Health/cpu.ps1", "CPU"),
    ("Health/memory.ps1", "Memory"),
    ("Health/gpu.ps1", "GPU"),
    ("Health/battery.ps1", "Battery"),
    ("Health/firewall.ps1", "Firewall"),
    ("Health/event-log.ps1", "Event log")
])
{
    public string BuildReport()
    {
        var sb = new StringBuilder();
        sb.Append("Windows Control Center — health report\n");
        sb.Append($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
        sb.Append($"Machine:   {Environment.MachineName}\n");
        sb.Append($"OS:        {Environment.OSVersion}\n");
        sb.Append(new string('-', 60)).Append('\n');
        foreach (var t in Tiles)
        {
            sb.Append($"[{t.Status.ToUpperInvariant()}] {t.Title}\n");
            if (!string.IsNullOrWhiteSpace(t.Summary))
                sb.Append($"  {t.Summary}\n");
            foreach (var d in t.Details)
                sb.Append($"    - {d}\n");
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
