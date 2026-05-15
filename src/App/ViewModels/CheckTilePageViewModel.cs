using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

public abstract partial class CheckTilePageViewModel : ViewModelBase
{
    public ObservableCollection<CheckTileViewModel> Tiles { get; }

    protected CheckTilePageViewModel(ScriptRunner runner, (string path, string title)[] scripts)
    {
        Tiles = new(scripts.Select(s => new CheckTileViewModel(runner, s.path, s.title)));
        foreach (var tile in Tiles) _ = tile.RunCachedAsync();
    }

    [RelayCommand]
    public Task RunAllAsync() => Task.WhenAll(Tiles.Select(t => t.RunAsync()));
}
