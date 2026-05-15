namespace WindowsControlCenter.ViewModels;

[AttributeUsage(AttributeTargets.Class)]
public sealed class PageAttribute : Attribute
{
    public string Title { get; }
    public int SortOrder { get; set; }
    public bool RequiresWindows { get; set; }

    public PageAttribute(string title) => Title = title;
}
