using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using WindowsControlCenter.Services;

namespace WindowsControlCenter;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length > 0)
        {
            if (args[0] == "--apply-tweak")
                return RunCliAsync(args).GetAwaiter().GetResult();
            if (args[0] == "--run-script")
                return CliRunScript.RunAsync(args).GetAwaiter().GetResult();
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    static async Task<int> RunCliAsync(string[] args)
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.Error.WriteLine("--apply-tweak is Windows-only.");
            return 4;
        }
        var services = App.BuildServices();
        var cli = services.GetRequiredService<CliApply>();
        return await cli.RunAsync(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .LogToTrace();
}
