using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using WindowsControlCenter.ViewModels;

namespace WindowsControlCenter.Views;

public partial class HealthView : UserControl
{
    public HealthView() => InitializeComponent();

    async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not HealthViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save health report",
            SuggestedFileName = $"health-report-{DateTime.Now:yyyyMMdd-HHmm}.txt",
            DefaultExtension = "txt",
            FileTypeChoices = [new FilePickerFileType("Text") { Patterns = ["*.txt"] }]
        });
        if (file is null) return;

        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(vm.BuildReport());
    }
}
