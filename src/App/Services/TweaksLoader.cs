using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using WindowsControlCenter.ViewModels;

namespace WindowsControlCenter.Services;

[SupportedOSPlatform("windows")]
public class TweaksLoader(
    TweakService tweakService,
    ManifestLoader manifest,
    TweakLedger ledger,
    AppState appState,
    ElevationHelper elevation,
    ElevatedRelaunch relaunch)
{
    public async Task PopulateAsync(
        ObservableCollection<TweakRowViewModel> target,
        string category,
        Action<string> log)
    {
        await ledger.LoadAsync();
        var all = await manifest.LoadTweaksAsync();
        target.Clear();
        foreach (var t in all.Where(t => t.Category == category))
            target.Add(new TweakRowViewModel(t, tweakService, ledger, appState, elevation, relaunch, log));
    }
}
