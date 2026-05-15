using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

public partial class CheckTileViewModel : ViewModelBase
{
    static readonly IBrush OkBrush = new SolidColorBrush(Color.Parse("#22C55E"));
    static readonly IBrush WarnBrush = new SolidColorBrush(Color.Parse("#F59E0B"));
    static readonly IBrush FailBrush = new SolidColorBrush(Color.Parse("#EF4444"));
    static readonly IBrush InfoBrush = new SolidColorBrush(Color.Parse("#3B82F6"));
    static readonly IBrush UnknownBrush = new SolidColorBrush(Color.Parse("#6B7280"));

    readonly ScriptRunner _runner;
    readonly string _scriptPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusBrush))]
    string _status = "unknown";

    [ObservableProperty] string _summary = "Not run yet";
    [ObservableProperty] bool _isBusy;
    [ObservableProperty] bool _isExpanded;

    public string Title { get; }
    public ObservableCollection<string> Details { get; } = [];
    public bool HasDetails => Details.Count > 0;

    public IBrush StatusBrush => Status switch
    {
        "ok" => OkBrush,
        "warn" => WarnBrush,
        "fail" => FailBrush,
        "info" => InfoBrush,
        _ => UnknownBrush
    };

    public CheckTileViewModel(ScriptRunner runner, string scriptPath, string title)
    {
        _runner = runner;
        _scriptPath = scriptPath;
        Title = title;
        Details.CollectionChanged += OnDetailsChanged;
    }

    void OnDetailsChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(HasDetails));

    [RelayCommand]
    public Task RunAsync() => RunInternalAsync(useCache: false);

    public Task RunCachedAsync() => RunInternalAsync(useCache: true);

    async Task RunInternalAsync(bool useCache)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await _runner.RunAsync(_scriptPath, useCache: useCache);
            Status = result.Status;
            Summary = string.IsNullOrWhiteSpace(result.Summary) ? result.Title : result.Summary;
            Details.Clear();
            foreach (var d in result.Details) Details.Add(d);
            if (!HasDetails) IsExpanded = false;
        }
        catch (Exception ex)
        {
            Status = "fail";
            Summary = ex.Message;
            Details.Clear();
            IsExpanded = false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    void ToggleExpand() => IsExpanded = !IsExpanded;
}
