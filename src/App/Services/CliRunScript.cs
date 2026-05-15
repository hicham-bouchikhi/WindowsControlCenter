using System.Text.Json;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

public static class CliRunScript
{
    public static async Task<int> RunAsync(string[] args)
    {
        var scriptIdx = Array.IndexOf(args, "--run-script");
        if (scriptIdx < 0 || scriptIdx + 1 >= args.Length)
        {
            Console.Error.WriteLine("Usage: WindowsControlCenter.exe --run-script <path> --script-output <file> [--dry-run] [-- script-args...]");
            return 2;
        }
        var scriptPath = args[scriptIdx + 1];

        var outputIdx = Array.IndexOf(args, "--script-output");
        if (outputIdx < 0 || outputIdx + 1 >= args.Length)
        {
            Console.Error.WriteLine("--script-output <file> is required.");
            return 2;
        }
        var outputFile = args[outputIdx + 1];

        var dryRun = args.Contains("--dry-run");

        // Everything after "--" is forwarded to the script
        var separatorIdx = Array.IndexOf(args, "--");
        IReadOnlyList<string>? extraArgs = separatorIdx >= 0
            ? args.Skip(separatorIdx + 1).ToArray()
            : null;

        var runner = new ScriptRunner();
        var result = await runner.RunAsync(scriptPath, dryRun, extraArgs);

        var json = JsonSerializer.Serialize(result, AppJsonContext.Default.ScriptResult);
        await File.WriteAllTextAsync(outputFile, json);
        return result.Status == "fail" ? 1 : 0;
    }
}
