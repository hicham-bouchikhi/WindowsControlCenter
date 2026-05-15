using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Models;
using WindowsControlCenter.Services;
using WindowsControlCenter.Views;

namespace WindowsControlCenter.ViewModels;

[Page("Applied", SortOrder = 110, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public partial class AppliedViewModel : ViewModelBase
{
    readonly TweakService _tweakService;
    readonly TweakLedger _ledger;
    readonly ManifestLoader _manifest;
    readonly ElevationHelper _elevation;
    readonly ElevatedRelaunch _relaunch;

    [ObservableProperty] string _statusLine = "";
    [ObservableProperty] bool _isLoading;

    public ObservableCollection<AppliedRowViewModel> Rows { get; } = new();

    public AppliedViewModel(TweakService tweakService, TweakLedger ledger, ManifestLoader manifest,
        ElevationHelper elevation, ElevatedRelaunch relaunch)
    {
        _tweakService = tweakService;
        _ledger = ledger;
        _manifest = manifest;
        _elevation = elevation;
        _relaunch = relaunch;
        _ledger.Changed += () => _ = ReloadAsync();
        _ = ReloadAsync();
    }

    [RelayCommand]
    public async Task ReloadAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        try
        {
            await _ledger.LoadAsync();
            var tweaks = (await _manifest.LoadTweaksAsync()).ToDictionary(t => t.Id);
            Rows.Clear();
            var applied = _ledger.Entries
                .Where(e => e.Status == "applied")
                .OrderByDescending(e => e.AppliedAt);
            foreach (var entry in applied)
            {
                if (!tweaks.TryGetValue(entry.TweakId, out var tweak)) continue;
                Rows.Add(new AppliedRowViewModel(entry, tweak, _tweakService, _elevation, _relaunch, _ledger,
                    m => StatusLine = m, ReloadAsync));
            }
            StatusLine = Rows.Count == 0
                ? "Nothing applied yet."
                : $"{Rows.Count} applied tweak(s).";
        }
        finally { IsLoading = false; }
    }

    public override Task RefreshAsync() => ReloadAsync();
}

[SupportedOSPlatform("windows")]
public partial class AppliedRowViewModel : ViewModelBase
{
    readonly TweakService _tweakService;
    readonly ElevationHelper _elevation;
    readonly ElevatedRelaunch _relaunch;
    readonly TweakLedger _ledger;
    readonly TweakDefinition _tweak;
    readonly LedgerEntry _entry;
    readonly Action<string> _log;
    readonly Func<Task> _reload;

    [ObservableProperty] bool _isBusy;

    public string Name => _tweak.Name;
    public string Category => _tweak.Category;
    public string AppliedAt => _entry.AppliedAt.ToString("yyyy-MM-dd HH:mm");
    public string BackupPath => _entry.BackupPath;

    public AppliedRowViewModel(
        LedgerEntry entry,
        TweakDefinition tweak,
        TweakService tweakService,
        ElevationHelper elevation,
        ElevatedRelaunch relaunch,
        TweakLedger ledger,
        Action<string> log,
        Func<Task> reload)
    {
        _entry = entry;
        _tweak = tweak;
        _tweakService = tweakService;
        _elevation = elevation;
        _relaunch = relaunch;
        _ledger = ledger;
        _log = log;
        _reload = reload;
    }

    [RelayCommand]
    async Task RevertAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            if (_tweak.RequiresAdmin && !_elevation.IsElevated())
            {
                var result = await _relaunch.ApplyTweakAsync(_tweak.Id, turningOn: false);
                switch (result)
                {
                    case ElevatedResult.Applied:
                        await _ledger.LoadAsync();
                        _log($"Reverted: {_tweak.Name} (elevated)");
                        await _reload();
                        break;
                    case ElevatedResult.Cancelled:
                        _log($"UAC cancelled: {_tweak.Name}");
                        break;
                    default:
                        _log($"Elevated revert failed: {_tweak.Name}");
                        break;
                }
                return;
            }

            await _tweakService.RevertAsync(_tweak);
            _log($"Reverted: {_tweak.Name}");
            await _reload();
        }
        catch (Exception ex)
        {
            _log($"Revert failed: {_tweak.Name}: {ex.Message}");
        }
        finally { IsBusy = false; }
    }
}
