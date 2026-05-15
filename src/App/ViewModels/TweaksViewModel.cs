using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Tweaks", SortOrder = 95, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public partial class TweaksViewModel : ViewModelBase
{
    readonly TweakService _tweakService;
    readonly ManifestLoader _manifest;
    readonly TweakLedger _ledger;
    readonly AppState _appState;
    readonly ElevationHelper _elevation;
    readonly ElevatedRelaunch _relaunch;
    static readonly HashSet<string> CategoriesWithDedicatedPage =
        new(StringComparer.OrdinalIgnoreCase) { "gaming", "shell", "privacy", "network", "storage", "power" };

    readonly List<TweakRowViewModel> _all = [];

    [ObservableProperty] string _filter = "";
    [ObservableProperty] string _statusLine = "";

    public ObservableCollection<TweakGroup> Groups { get; } = [];

    public TweaksViewModel(
        TweakService tweakService,
        ManifestLoader manifest,
        TweakLedger ledger,
        AppState appState,
        ElevationHelper elevation,
        ElevatedRelaunch relaunch)
    {
        _tweakService = tweakService;
        _manifest = manifest;
        _ledger = ledger;
        _appState = appState;
        _elevation = elevation;
        _relaunch = relaunch;
        _ = LoadAsync();
    }

    async Task LoadAsync()
    {
        await _ledger.LoadAsync();
        var all = await _manifest.LoadTweaksAsync();
        _all.Clear();
        foreach (var t in all.Where(t => !CategoriesWithDedicatedPage.Contains(t.Category)))
            _all.Add(new TweakRowViewModel(t, _tweakService, _ledger, _appState, _elevation, _relaunch, m => StatusLine = m));
        Rebuild();
    }

    partial void OnFilterChanged(string value) => Rebuild();

    void Rebuild()
    {
        Groups.Clear();
        if (!_all.Any())
        {
            StatusLine = "No ungrouped tweaks. Check the category pages in the sidebar.";
            return;
        }
        var f = Filter.Trim();
        IEnumerable<TweakRowViewModel> source = _all;
        if (f.Length > 0)
            source = _all.Where(r =>
                r.Name.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.Description.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.Tweak.Id.Contains(f, StringComparison.OrdinalIgnoreCase));

        foreach (var g in source.GroupBy(r => r.Tweak.Category).OrderBy(g => g.Key))
            Groups.Add(new TweakGroup(g.Key, [.. g]));
    }

    public override Task RefreshAsync()
    {
        foreach (var t in _all) t.SyncFromRegistry();
        return Task.CompletedTask;
    }
}

public class TweakGroup(string category, IReadOnlyList<TweakRowViewModel> rows)
{
    public string Title { get; } = char.ToUpperInvariant(category[0]) + category[1..];
    public IReadOnlyList<TweakRowViewModel> Rows { get; } = rows;
    public string CountLabel => Rows.Count.ToString();
}
