using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Windowing;
using WindowsControlCenter.ViewModels;

namespace WindowsControlCenter.Views;

public partial class MainWindow : AppWindow
{
    public MainWindow()
    {
        InitializeComponent();
        TitleBar.ExtendsContentIntoTitleBar = true;
        TitleBar.TitleBarHitTestType = TitleBarHitTestType.Complex;
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    void OnLoaded(object? sender, RoutedEventArgs e)
    {
        UpdateTopBarPadding();
        PropertyChanged += (_, args) =>
        {
            if (args.Property == WindowStateProperty) UpdateTopBarPadding();
        };
    }

    void UpdateTopBarPadding()
    {
        var left = Math.Max(16, (int)TitleBar.LeftInset);
        var right = Math.Max(16, (int)TitleBar.RightInset);
        TopBar.Padding = new Thickness(left, 0, right, 0);
    }

    void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        Nav.MenuItems.Clear();
        foreach (var page in vm.Pages)
        {
            Nav.MenuItems.Add(new NavigationViewItem
            {
                Content = page.Title,
                IconSource = page.Icon,
                Tag = page
            });
        }

        Nav.SelectionChanged += (_, args) =>
        {
            if (args.SelectedItem is NavigationViewItem nvi && nvi.Tag is PageEntry entry)
                vm.SelectedPage = entry;
        };

        if (Nav.MenuItems.Count > 0)
            Nav.SelectedItem = Nav.MenuItems[0];
    }
}
