using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using FluentAvalonia.UI.Controls;
using Microsoft.Extensions.DependencyInjection;
using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    readonly IServiceProvider _services;

    [ObservableProperty] PageEntry? _selectedPage;
    [ObservableProperty] ViewModelBase? _currentPageViewModel;

    public ObservableCollection<PageEntry> Pages { get; }
    public AppState AppState { get; }

    static readonly Dictionary<Type, Symbol> Icons = new()
    {
        [typeof(OverviewViewModel)] = Symbol.Home,
        [typeof(HealthViewModel)] = Symbol.Refresh,
        [typeof(NetworkViewModel)] = Symbol.Globe,
        [typeof(GamingViewModel)] = Symbol.Video,
        [typeof(PowerViewModel)] = Symbol.Shuffle,
        [typeof(DriversViewModel)] = Symbol.Refresh,
        [typeof(ServicesViewModel)] = Symbol.Setting,
        [typeof(TasksViewModel)] = Symbol.Save,
        [typeof(StartupViewModel)] = Symbol.Play,
        [typeof(StorageViewModel)] = Symbol.Save,
        [typeof(PrivacyViewModel)] = Symbol.Pin,
        [typeof(TweaksViewModel)] = Symbol.Edit,
        [typeof(ShellViewModel)] = Symbol.Pin,
        [typeof(AppliedViewModel)] = Symbol.Bookmarks,
    };

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "Page VMs are all directly referenced and preserved.")]
    public MainWindowViewModel(IServiceProvider services, AppState appState)
    {
        _services = services;
        AppState = appState;

        var isWindows = OperatingSystem.IsWindows();

        Pages = new(
            from type in typeof(ViewModelBase).Assembly.GetTypes()
            where !type.IsAbstract
               && typeof(ViewModelBase).IsAssignableFrom(type)
            let attr = type.GetCustomAttribute<PageAttribute>()
            where attr != null
            where isWindows || !attr.RequiresWindows
            orderby attr.SortOrder
            select new PageEntry
            {
                Title = attr.Title,
                Icon = Icons.TryGetValue(type, out var s) ? new SymbolIconSource { Symbol = s } : null,
                ViewModelType = type,
                RequiresWindows = attr.RequiresWindows
            }
        );

        SelectedPage = Pages.FirstOrDefault();
    }

    partial void OnSelectedPageChanged(PageEntry? value)
    {
        if (value is null) return;
        CurrentPageViewModel = (ViewModelBase?)_services.GetService(value.ViewModelType);
        if (CurrentPageViewModel is not null)
            _ = CurrentPageViewModel.RefreshAsync();
    }
}
