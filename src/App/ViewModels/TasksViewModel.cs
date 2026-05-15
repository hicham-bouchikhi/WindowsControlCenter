using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Models;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Scheduled Tasks", SortOrder = 65)]
public partial class TasksViewModel : ViewModelBase
{
    readonly ScriptRunner _runner;
    readonly ScriptAction _action;
    readonly List<TaskRowViewModel> _all = [];

    [ObservableProperty] string _filter = "";
    [ObservableProperty] bool _isLoading;
    [ObservableProperty] string _statusLine = "";

    public ObservableCollection<TaskRowViewModel> Visible { get; } = new();

    public TasksViewModel(ScriptRunner runner, ScriptAction action)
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
            var result = await _runner.RunAsync("Tasks/list.ps1");
            _all.Clear();
            if (result.Tasks is not null)
            {
                foreach (var t in result.Tasks.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase))
                    _all.Add(new TaskRowViewModel(t, _action, m => StatusLine = m, ReloadAsync));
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
        IEnumerable<TaskRowViewModel> source = _all;
        if (f.Length > 0)
            source = _all.Where(r =>
                r.DisplayName.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                r.TaskPath.Contains(f, StringComparison.OrdinalIgnoreCase));
        foreach (var r in source) Visible.Add(r);
    }
}

public partial class TaskRowViewModel : ViewModelBase
{
    readonly ScriptAction _action;
    readonly Action<string> _log;
    readonly Func<Task> _reload;
    readonly TaskInfo _info;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEnable), nameof(CanDisable), nameof(CanRun))]
    bool _isBusy;

    public string DisplayName => _info.Name;
    public string TaskPath => _info.TaskPath;
    public string State => _info.State;
    public string? Description => _info.Description;
    public string? LastRunTime => _info.LastRunTime;

    public bool CanEnable => !IsBusy && State != "Ready";
    public bool CanDisable => !IsBusy && State != "Disabled";
    public bool CanRun => !IsBusy && State == "Ready";

    public TaskRowViewModel(TaskInfo info, ScriptAction action, Action<string> log, Func<Task> reload)
    {
        _info = info;
        _action = action;
        _log = log;
        _reload = reload;
    }

    [RelayCommand] Task EnableAsync() => RunAsync("enable");
    [RelayCommand] Task DisableAsync() => RunAsync("disable");
    [RelayCommand] Task RunTaskAsync() => RunAsync("run");

    async Task RunAsync(string verb)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await _action.RunAsync(
                "Tasks/control.ps1",
                $"{verb} {_info.Name}",
                "Changing scheduled tasks can affect Windows updates, maintenance, and background operations.",
                ["-Name", _info.Name, "-TaskPath", _info.TaskPath, "-Action", verb],
                requiresAdmin: true);
            _log(result.LogLine);
            if (result.Status == ScriptActionStatus.Applied) await _reload();
        }
        catch (Exception ex)
        {
            _log($"Failed: {verb} {_info.Name}: {ex.Message}");
        }
        finally { IsBusy = false; }
    }
}
