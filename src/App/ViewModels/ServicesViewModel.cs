using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Models;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Services", SortOrder = 60)]
public partial class ServicesViewModel : ViewModelBase
{
    readonly ScriptRunner _runner;
    readonly ScriptAction _action;
    readonly List<ServiceRowViewModel> _all = [];

    [ObservableProperty] string _filter = "";
    [ObservableProperty] bool _isLoading;
    [ObservableProperty] string _statusLine = "";

    public ObservableCollection<ServiceRowViewModel> Visible { get; } = [];

    public ServicesViewModel(ScriptRunner runner, ScriptAction action)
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
            var result = await _runner.RunAsync("Services/list.ps1");
            _all.Clear();
            if (result.Services is not null)
            {
                foreach (var s in result.Services.OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase))
                    _all.Add(new ServiceRowViewModel(s, _action, m => StatusLine = m, ReloadAsync));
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
        IEnumerable<ServiceRowViewModel> source = _all;
        if (f.Length > 0)
            source = _all.Where(r =>
                r.DisplayName.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.Name.Contains(f, StringComparison.OrdinalIgnoreCase));
        foreach (var r in source) Visible.Add(r);
    }
}

public partial class ServiceRowViewModel(
    ServiceInfo info, ScriptAction action, Action<string> log, Func<Task> reload) : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart), nameof(CanStop))]
    bool _isBusy;

    public string Name => info.Name;
    public string DisplayName => info.DisplayName;
    public string State => info.State;
    public string StartType => info.StartType;
    public string? Description => info.Description;

    public bool CanStart => !IsBusy && State != "Running";
    public bool CanStop => !IsBusy && State == "Running";

    [RelayCommand]
    Task StartAsync() => RunAsync("start");

    [RelayCommand]
    Task StopAsync() => RunAsync("stop");

    [RelayCommand]
    Task RestartAsync() => RunAsync("restart");

    async Task RunAsync(string verb)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await action.RunAsync(
                "Services/control.ps1",
                $"{verb} {info.DisplayName}",
                "Stopping critical services can crash apps or hang Windows. Make sure you know what this one does.",
                ["-Name", info.Name, "-Action", verb],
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
