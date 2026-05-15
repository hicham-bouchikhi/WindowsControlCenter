using CommunityToolkit.Mvvm.ComponentModel;

namespace WindowsControlCenter.Services;

public partial class AppState : ObservableObject
{
    [ObservableProperty] bool _dryRun;
}
