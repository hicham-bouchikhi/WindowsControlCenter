using WindowsControlCenter.Models;
using WindowsControlCenter.Views;

namespace WindowsControlCenter.Services;

public class ScriptAction(ScriptRunner runner, AppState appState, ElevationHelper elevation, ElevatedScriptRunner elevatedScript)
{
    public async Task<ScriptActionResult> RunAsync(
        string scriptPath,
        string actionName,
        string? warning = null,
        IReadOnlyList<string>? args = null,
        bool requiresAdmin = false)
    {
        var preview = await runner.RunAsync(scriptPath, dryRun: true, extraArgs: args);
        var changes = preview.PlannedChanges ?? [];
        var ok = await ConfirmChangesWindow.ShowAsync(actionName, warning, changes, appState.DryRun);
        if (!ok) return new(ScriptActionStatus.Cancelled, actionName, preview);
        if (appState.DryRun) return new(ScriptActionStatus.DryRun, actionName, preview);

        ScriptResult real;
        bool viaElevation = requiresAdmin && !elevation.IsElevated();

        if (viaElevation)
            real = await elevatedScript.RunAsync(scriptPath, extraArgs: args);
        else
            real = await runner.RunAsync(scriptPath, extraArgs: args);

        var status = viaElevation && real.Status == "fail"
            ? ScriptActionStatus.Cancelled
            : ScriptActionStatus.Applied;

        return new(status, actionName, real);
    }
}

public enum ScriptActionStatus { Applied, Cancelled, DryRun }

public record ScriptActionResult(ScriptActionStatus Status, string ActionName, ScriptResult Result)
{
    public string LogLine => Status switch
    {
        ScriptActionStatus.Cancelled => $"Cancelled: {ActionName}",
        ScriptActionStatus.DryRun => $"Dry-run: {ActionName}. {Result.Summary}",
        _ => $"{Result.Title}: {Result.Summary}"
    };
}
