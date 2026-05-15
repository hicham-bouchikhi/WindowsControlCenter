using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Overview", SortOrder = 0)]
public class OverviewViewModel(ScriptRunner runner) : CheckTilePageViewModel(runner,
[
    ("Network/dns-health.ps1", "DNS health"),
    ("Health/uptime.ps1", "Uptime"),
    ("Health/pending-reboot.ps1", "Pending reboot"),
    ("Storage/temp-size.ps1", "Temp files size")
]);
