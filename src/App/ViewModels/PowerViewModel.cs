using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Power", SortOrder = 40, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public partial class PowerViewModel : CheckTilePageViewModel
{
    readonly ScriptAction _action;

    [ObservableProperty] bool _isBusyAction;
    [ObservableProperty] string _actionLog = "";

    public ObservableCollection<TweakRowViewModel> Tweaks { get; } = [];

    public bool HasTweaks => Tweaks.Count > 0;

    public PowerViewModel(ScriptRunner runner, ScriptAction action, TweaksLoader tweaksLoader)
        : base(runner, [("Power/power-plan.ps1", "Power plan")])
    {
        _action = action;
        Tweaks.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasTweaks));
        _ = tweaksLoader.PopulateAsync(Tweaks, "power", m => ActionLog = m);
    }

    [RelayCommand] Task SetBalancedAsync() => SetPlanAsync("Balanced");
    [RelayCommand] Task SetHighPerformanceAsync() => SetPlanAsync("HighPerformance");
    [RelayCommand] Task SetPowerSaverAsync() => SetPlanAsync("PowerSaver");

    async Task SetPlanAsync(string plan)
    {
        if (IsBusyAction) return;
        IsBusyAction = true;
        try
        {
            var result = await _action.RunAsync(
                "Power/set-plan.ps1",
                $"Power: {plan}",
                "Changes the active power scheme for the entire system.",
                ["-Plan", plan],
                requiresAdmin: true);
            ActionLog = result.LogLine;
            if (result.Status == ScriptActionStatus.Applied)
                foreach (var t in Tiles) _ = t.RunAsync();
        }
        catch (Exception ex)
        {
            ActionLog = $"Failed: Power {plan}: {ex.Message}";
        }
        finally { IsBusyAction = false; }
    }
}
