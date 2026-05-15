using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Storage", SortOrder = 70, RequiresWindows = true)]
[SupportedOSPlatform("windows")]
public partial class StorageViewModel : CheckTilePageViewModel
{
    readonly ScriptAction _action;

    [ObservableProperty] bool _isBusyAction;
    [ObservableProperty] string _actionLog = "";

    public ObservableCollection<TweakRowViewModel> Tweaks { get; } = [];

    public bool HasTweaks => Tweaks.Count > 0;

    public StorageViewModel(ScriptRunner runner, ScriptAction action, TweaksLoader tweaksLoader)
        : base(runner,
        [
            ("Storage/drives.ps1", "Drives"),
            ("Storage/smart.ps1", "SMART"),
            ("Storage/recycle-bin.ps1", "Recycle Bin"),
            ("Storage/temp-size.ps1", "Temp files size")
        ])
    {
        _action = action;
        Tweaks.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasTweaks));
        _ = tweaksLoader.PopulateAsync(Tweaks, "storage", m => ActionLog = m);
    }

    [RelayCommand]
    Task ClearTempAsync() => RunActionAsync("Storage/clear-temp.ps1", "Clear temp files", requiresAdmin: true);

    [RelayCommand]
    Task EmptyRecycleBinAsync() => RunActionAsync(
        "Storage/empty-recycle-bin.ps1",
        "Empty Recycle Bin",
        "Permanently deletes everything in the Recycle Bin. There is no undo.");

    async Task RunActionAsync(string script, string name, string? warning = null, bool requiresAdmin = false)
    {
        if (IsBusyAction) return;
        IsBusyAction = true;
        try
        {
            var result = await _action.RunAsync(script, name, warning, requiresAdmin: requiresAdmin);
            ActionLog = result.LogLine;
            if (result.Status == ScriptActionStatus.Applied)
                foreach (var t in Tiles) _ = t.RunAsync();
        }
        catch (Exception ex)
        {
            ActionLog = $"Failed: {name}: {ex.Message}";
        }
        finally { IsBusyAction = false; }
    }
}
