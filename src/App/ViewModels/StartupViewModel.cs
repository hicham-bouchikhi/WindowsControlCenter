using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Models;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Startup", SortOrder = 67)]
public partial class StartupViewModel : ViewModelBase
{
    readonly ScriptRunner _runner;
    readonly ScriptAction _action;
    readonly List<StartupRowViewModel> _all = [];

    [ObservableProperty] string _filter = "";
    [ObservableProperty] bool _isLoading;
    [ObservableProperty] string _statusLine = "";

    public ObservableCollection<StartupRowViewModel> Visible { get; } = [];

    public StartupViewModel(ScriptRunner runner, ScriptAction action)
    {
        _runner = runner;
        _action = action;
        _ = ReloadAsync();
    }

    [RelayCommand]
    public async Task ReloadAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        try
        {
            var result = await _runner.RunAsync("Startup/list.ps1");
            _all.Clear();
            if (result.Startup is not null)
            {
                foreach (var s in result.Startup.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
                    _all.Add(new StartupRowViewModel(s, _action, m => StatusLine = m, ReloadAsync));
            }
            StatusLine = result.Summary;
            ApplyFilter();
        }
        finally { IsLoading = false; }
    }

    partial void OnFilterChanged(string value) => ApplyFilter();

    void ApplyFilter()
    {
        Visible.Clear();
        var f = Filter.Trim();
        IEnumerable<StartupRowViewModel> source = _all;
        if (f.Length > 0)
            source = _all.Where(r =>
                r.Name.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.Command.Contains(f, StringComparison.OrdinalIgnoreCase));
        foreach (var r in source) Visible.Add(r);
    }
}

public partial class StartupRowViewModel(
    StartupInfo info, ScriptAction action, Action<string> log, Func<Task> reload) : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEnable), nameof(CanDisable))]
    bool _isBusy;

    public string Name => info.Name;
    public string Location => info.Location;
    public string Command => info.Command;
    public bool Enabled => info.Enabled;
    public string StateLabel => info.Enabled ? "Enabled" : "Disabled";

    public bool CanEnable => !IsBusy && !info.Enabled;
    public bool CanDisable => !IsBusy && info.Enabled;

    [RelayCommand] Task EnableAsync() => RunAsync("enable");
    [RelayCommand] Task DisableAsync() => RunAsync("disable");

    async Task RunAsync(string verb)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await action.RunAsync(
                "Startup/control.ps1",
                $"{verb} {info.Name}",
                "Disabling required startup apps may break tray icons, hotkey daemons, or sync clients.",
                ["-Name", info.Name, "-Location", info.Location, "-Action", verb],
                requiresAdmin: true);
            log(result.LogLine);
            if (result.Status == ScriptActionStatus.Applied) await reload();
        }
        catch (Exception ex)
        {
            log($"Failed: {verb} {info.Name}: {ex.Message}");
        }
        finally { IsBusy = false; }
    }
}
