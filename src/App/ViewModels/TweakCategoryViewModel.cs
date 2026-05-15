using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[SupportedOSPlatform("windows")]
public abstract partial class TweakCategoryViewModel : ViewModelBase
{
    readonly TweakService _tweakService;
    readonly ManifestLoader _manifest;
    readonly TweakLedger _ledger;
    readonly AppState _appState;
    readonly ElevationHelper _elevation;
    readonly ElevatedRelaunch _relaunch;
    readonly string _category;

    [ObservableProperty] string _statusLine = "";

    public ObservableCollection<TweakRowViewModel> Tweaks { get; } = [];

    protected TweakCategoryViewModel(
        TweakService tweakService,
        ManifestLoader manifest,
        TweakLedger ledger,
        AppState appState,
        ElevationHelper elevation,
        ElevatedRelaunch relaunch,
        string category)
    {
        _tweakService = tweakService;
        _manifest = manifest;
        _ledger = ledger;
        _appState = appState;
        _elevation = elevation;
        _relaunch = relaunch;
        _category = category;
        _ = LoadAsync();
    }

    async Task LoadAsync()
    {
        await _ledger.LoadAsync();
        var all = await _manifest.LoadTweaksAsync();
        foreach (var t in all.Where(t => t.Category == _category))
            Tweaks.Add(new TweakRowViewModel(t, _tweakService, _ledger, _appState, _elevation, _relaunch, m => StatusLine = m));
    }

    public override Task RefreshAsync()
    {
        foreach (var t in Tweaks) t.SyncFromRegistry();
        return Task.CompletedTask;
    }
}
