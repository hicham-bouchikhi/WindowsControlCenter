using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using WindowsControlCenter.Services;
using WindowsControlCenter.ViewModels;
using WindowsControlCenter.Views;

namespace WindowsControlCenter;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Services = BuildServices();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "Page VMs are all directly referenced and preserved.")]
    [UnconditionalSuppressMessage("Trimming", "IL2062:DynamicallyAccessedMembers",
        Justification = "types survive trimming.")]
    [UnconditionalSuppressMessage("Trimming", "IL2072:DynamicallyAccessedMembers",
        Justification = "types survive trimming.")]
    public static IServiceProvider BuildServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<AppState>();
        services.AddSingleton<ScriptRunner>();
        services.AddSingleton<RegistryBackup>();
        services.AddSingleton<TweakLedger>();
        services.AddSingleton<ManifestLoader>();
        services.AddSingleton<TweakService>();
        services.AddSingleton<ScriptAction>();
        services.AddSingleton<ElevationHelper>();
        services.AddSingleton<ElevatedRelaunch>();
        services.AddSingleton<ElevatedScriptRunner>();
        services.AddSingleton<CliApply>();
        services.AddSingleton<TweaksLoader>();

        foreach (var type in typeof(ViewModelBase).Assembly.GetTypes())
        {
            if (!type.IsAbstract && typeof(ViewModelBase).IsAssignableFrom(type)
                && type.GetCustomAttributes(typeof(PageAttribute), false).Length > 0)
            {
                services.AddSingleton(type);
            }
        }

        services.AddSingleton<MainWindowViewModel>();

        return services.BuildServiceProvider();
    }
}
