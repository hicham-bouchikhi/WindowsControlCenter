using Avalonia.Controls;
using Avalonia.Controls.Templates;
using System.Diagnostics.CodeAnalysis;
using WindowsControlCenter.ViewModels;

namespace WindowsControlCenter.Views;

public class PageTemplateSelector : IDataTemplate
{
    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "All page VMs and views are directly referenced by the assembly and preserved by the DynamicDependency list below.")]
    [UnconditionalSuppressMessage("Trimming", "IL2072:DynamicallyAccessedMembers",
        Justification = "types are preserved.")]
    public Control? Build(object? param)
    {
        if (param is not ViewModelBase vm)
            return new TextBlock { Text = "Unknown page" };

        var viewTypeName = vm.GetType().FullName!.Replace("ViewModel", "View");
        var viewType = vm.GetType().Assembly.GetType(viewTypeName);
        if (viewType is null)
            return new TextBlock { Text = $"No view for {vm.GetType().Name}" };

        return (Control)Activator.CreateInstance(viewType)!;
    }

    public bool Match(object? data) => data is ViewModelBase;

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(OverviewView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(HealthView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(DriversView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(NetworkView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(GamingView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(PowerView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(ServicesView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(TasksView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(StorageView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(PrivacyView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(TweaksView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(ShellView))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor,
        typeof(AppliedView))]
    static void TrimRoot() { }
}
