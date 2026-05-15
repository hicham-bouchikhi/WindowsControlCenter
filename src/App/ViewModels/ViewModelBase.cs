using CommunityToolkit.Mvvm.ComponentModel;

namespace WindowsControlCenter.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public virtual Task RefreshAsync() => Task.CompletedTask;
}
