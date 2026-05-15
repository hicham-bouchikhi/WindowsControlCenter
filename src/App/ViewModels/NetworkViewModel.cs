using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Network", SortOrder = 20, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public partial class NetworkViewModel : CheckTilePageViewModel
{
    readonly ScriptAction _action;

    [ObservableProperty] bool _isBusyAction;
    [ObservableProperty] string _actionLog = "";

    public ObservableCollection<TweakRowViewModel> Tweaks { get; } = [];

    public bool HasTweaks => Tweaks.Count > 0;

    public NetworkViewModel(ScriptRunner runner, ScriptAction action, TweaksLoader tweaksLoader)
        : base(runner,
        [
            ("Network/dns-health.ps1", "DNS health"),
            ("Network/public-ip.ps1", "Public IP + DNS server"),
            ("Network/adapters.ps1", "Adapters"),
            ("Network/wifi.ps1", "Wi-Fi"),
            ("Network/listening-ports.ps1", "Listening ports")
        ])
    {
        _action = action;
        Tweaks.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasTweaks));
        _ = tweaksLoader.PopulateAsync(Tweaks, "network", m => ActionLog = m);
    }

    public ObservableCollection<CheckTileViewModel> Checks => Tiles;

    [RelayCommand]
    async Task FlushDnsAsync()
    {
        if (IsBusyAction) return;
        IsBusyAction = true;
        try
        {
            var result = await _action.RunAsync("Network/flush-dns.ps1", "Flush DNS");
            ActionLog = result.LogLine;
            if (result.Status == ScriptActionStatus.Applied)
                foreach (var t in Tiles) _ = t.RunAsync();
        }
        catch (Exception ex)
        {
            ActionLog = $"Failed: Flush DNS: {ex.Message}";
        }
        finally { IsBusyAction = false; }
    }

    [RelayCommand]
    async Task SetDnsAsync(string profile)
    {
        if (IsBusyAction) return;
        IsBusyAction = true;
        try
        {
            var result = await _action.RunAsync(
                "Network/dns-set.ps1",
                $"DNS: {profile}",
                "Changes the DNS server on every active physical adapter.",
                ["-Profile", profile],
                requiresAdmin: true);
            ActionLog = result.LogLine;
            if (result.Status == ScriptActionStatus.Applied)
                foreach (var t in Tiles) _ = t.RunAsync();
        }
        catch (Exception ex)
        {
            ActionLog = $"Failed: DNS {profile}: {ex.Message}";
        }
        finally { IsBusyAction = false; }
    }
}
