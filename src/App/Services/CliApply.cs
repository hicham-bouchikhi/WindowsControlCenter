using System.Runtime.Versioning;

namespace WindowsControlCenter.Services;

[SupportedOSPlatform("windows")]
public class CliApply(ManifestLoader manifest, TweakService tweaks, TweakLedger ledger)
{
    public async Task<int> RunAsync(string[] args)
    {
        var idIdx = Array.IndexOf(args, "--apply-tweak");
        if (idIdx < 0 || idIdx + 1 >= args.Length)
        {
            Console.Error.WriteLine("Usage: WindowsControlCenter.exe --apply-tweak <id> [--off]");
            return 2;
        }
        var id = args[idIdx + 1];
        var turningOn = !args.Contains("--off");

        var all = await manifest.LoadTweaksAsync();
        var tweak = all.FirstOrDefault(t => t.Id == id);
        if (tweak is null)
        {
            Console.Error.WriteLine($"Unknown tweak id: {id}");
            return 3;
        }

        await ledger.LoadAsync();
        try
        {
            if (turningOn) await tweaks.ApplyAsync(tweak);
            else await tweaks.ApplyOffAsync(tweak);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Apply failed: {ex.Message}");
            return 1;
        }
    }
}
