using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using WindowsControlCenter.Models;
using WindowsControlCenter.ViewModels;

namespace WindowsControlCenter.Views;

public partial class ConfirmChangesWindow : Window
{
    public ConfirmChangesWindow() => InitializeComponent();

    void OnApply(object? sender, RoutedEventArgs e) => Close(true);
    void OnCancel(object? sender, RoutedEventArgs e) => Close(false);

    public static async Task<bool> ShowAsync(
        string name,
        string? warning,
        IReadOnlyList<PlannedChange> changes,
        bool dryRun = false,
        string? intro = null)
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner is null) return false;

        var window = new ConfirmChangesWindow
        {
            DataContext = new ConfirmChangesViewModel(name, warning, intro, changes, dryRun)
        };
        return await window.ShowDialog<bool>(owner);
    }
}
