using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Models;
using WindowsControlCenter.Services;
using WindowsControlCenter.Views;

namespace WindowsControlCenter.ViewModels;

[Page("Gaming", SortOrder = 30, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public class GamingViewModel(TweakService tweakService, ManifestLoader manifest, TweakLedger ledger, AppState appState, ElevationHelper elevation, ElevatedRelaunch relaunch)
    : TweakCategoryViewModel(tweakService, manifest, ledger, appState, elevation, relaunch, "gaming");

[Page("Privacy", SortOrder = 85, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public class PrivacyViewModel(TweakService tweakService, ManifestLoader manifest, TweakLedger ledger, AppState appState, ElevationHelper elevation, ElevatedRelaunch relaunch)
    : TweakCategoryViewModel(tweakService, manifest, ledger, appState, elevation, relaunch, "privacy");

[Page("Taskbar & Shell", SortOrder = 90, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public class ShellViewModel(TweakService tweakService, ManifestLoader manifest, TweakLedger ledger, AppState appState, ElevationHelper elevation, ElevatedRelaunch relaunch)
    : TweakCategoryViewModel(tweakService, manifest, ledger, appState, elevation, relaunch, "shell");

[SupportedOSPlatform("windows")]
public partial class TweakRowViewModel : ViewModelBase
{
    readonly TweakService _tweakService;
    readonly TweakLedger _ledger;
    readonly AppState _appState;
    readonly ElevationHelper _elevation;
    readonly ElevatedRelaunch _relaunch;
    readonly Action<string> _log;
    bool _suppressToggle;

    public TweakDefinition Tweak { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    bool _isOn;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    bool _isBusy;

    public string Name => Tweak.Name;
    public string Description => Tweak.Description;
    public bool RequiresAdmin => Tweak.RequiresAdmin;
    public bool RequiresRestart => Tweak.RequiresRestart;
    public bool IsValid => Tweak.ValidationErrors.Count == 0;
    public string ErrorMessage => string.Join("; ", Tweak.ValidationErrors);
    public double RowOpacity => IsValid ? 1.0 : 0.5;
    public bool CanToggle => IsValid && !IsBusy;
    public string RegistryPaths => string.Join("\n", Tweak.Registry.Select(r =>
        r.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase) ? r.Path : $"{r.Path}\\{r.Name}"));

    public TweakRowViewModel(
        TweakDefinition tweak,
        TweakService tweakService,
        TweakLedger ledger,
        AppState appState,
        ElevationHelper elevation,
        ElevatedRelaunch relaunch,
        Action<string> log)
    {
        Tweak = tweak;
        _tweakService = tweakService;
        _ledger = ledger;
        _appState = appState;
        _elevation = elevation;
        _relaunch = relaunch;
        _log = log;
        if (IsValid)
            SyncFromRegistry();
    }

    public void SyncFromRegistry()
    {
        if (!IsValid) return;
        _suppressToggle = true;
        try { IsOn = _tweakService.IsCurrentlyOn(Tweak); }
        catch { IsOn = false; }
        finally { _suppressToggle = false; }
    }

    async partial void OnIsOnChanged(bool oldValue, bool newValue)
    {
        if (_suppressToggle || IsBusy || !IsValid) return;

        IsBusy = true;
        try
        {
            var changes = newValue
                ? _tweakService.BuildDryRun(Tweak)
                : _tweakService.BuildDryRunOff(Tweak);

            var confirmed = await ConfirmChangesWindow.ShowAsync(
                Tweak.Name,
                Tweak.Warning,
                changes,
                _appState.DryRun,
                intro: "The following registry changes will be made. A .reg backup of the current values is written first so this can be reverted later.");
            if (!confirmed)
            {
                _log(_appState.DryRun
                    ? $"Dry-run: {Tweak.Name} ({(newValue ? "on" : "off")})"
                    : $"Cancelled: {Tweak.Name}");
                Revert(oldValue);
                return;
            }

            if (Tweak.RequiresAdmin && !_elevation.IsElevated())
            {
                var result = await _relaunch.ApplyTweakAsync(Tweak.Id, newValue);
                switch (result)
                {
                    case ElevatedResult.Applied:
                        await _ledger.LoadAsync();
                        SyncFromRegistry();
                        _log($"{(newValue ? "Enabled" : "Disabled")}: {Tweak.Name} (elevated)");
                        break;
                    case ElevatedResult.Cancelled:
                        _log($"UAC cancelled: {Tweak.Name}");
                        Revert(oldValue);
                        break;
                    case ElevatedResult.Failed:
                        _log($"Elevated apply failed: {Tweak.Name}");
                        Revert(oldValue);
                        break;
                    default:
                        _log($"Could not relaunch elevated for {Tweak.Name}");
                        Revert(oldValue);
                        break;
                }
                return;
            }

            if (newValue) await _tweakService.ApplyAsync(Tweak);
            else await _tweakService.ApplyOffAsync(Tweak);

            _log($"{(newValue ? "Enabled" : "Disabled")}: {Tweak.Name}");
        }
        catch (Exception ex)
        {
            _log($"Failed: {Tweak.Name}: {ex.Message}");
            Revert(oldValue);
        }
        finally { IsBusy = false; }
    }

    void Revert(bool oldValue)
    {
        _suppressToggle = true;
        try { IsOn = oldValue; }
        finally { _suppressToggle = false; }
    }
}
