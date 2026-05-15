using FluentAvalonia.UI.Controls;

namespace WindowsControlCenter.ViewModels;

public class PageEntry
{
    public required string Title { get; init; }
    public required Type ViewModelType { get; init; }
    public IconSource? Icon { get; init; }
    public bool RequiresWindows { get; init; }
}
