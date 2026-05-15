using WindowsControlCenter.Models;

namespace WindowsControlCenter.ViewModels;

public class ConfirmChangesViewModel(
    string name, string? warning, string? intro, IReadOnlyList<PlannedChange> changes, bool dryRun) : ViewModelBase
{
    public string Name { get; } = name;
    public string? Warning { get; } = warning;
    public IReadOnlyList<PlannedChange> Changes { get; } = changes;
    public bool DryRun { get; } = dryRun;
    public string Title => DryRun ? $"{Name} (dry-run preview)" : Name;
    public bool HasWarning => !string.IsNullOrWhiteSpace(Warning);
    public bool CanApply => !DryRun;
    public string Intro => DryRun
        ? "Dry-run mode is on. These are the changes that would be made. Nothing will be written."
        : intro ?? "The following changes will be made.";
}
