using System.Runtime.Versioning;
using Microsoft.Win32;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

[SupportedOSPlatform("windows")]
public class TweakService(RegistryBackup backup, TweakLedger ledger)
{
    public List<PlannedChange> BuildDryRun(TweakDefinition tweak) =>
        BuildDryRun(tweak, on: true);

    public List<PlannedChange> BuildDryRunOff(TweakDefinition tweak) =>
        BuildDryRun(tweak, on: false);

    List<PlannedChange> BuildDryRun(TweakDefinition tweak, bool on) =>
        tweak.Registry.Select(r =>
        {
            var isDelete = r.Type.Equals("DELETE", StringComparison.OrdinalIgnoreCase);
            var isKey = r.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase);
            var next = on ? r.Value : r.OffValue;
            return new PlannedChange
            {
                Kind = isKey ? "registry-key" : "registry",
                Target = isKey ? r.Path : $"{r.Path}\\{r.Name}",
                Action = isKey ? (on ? "create" : "delete") : (isDelete ? "delete" : "set"),
                Current = ReadCurrent(r),
                Next = isKey ? (on ? "(create key)" : "(delete key)") : (isDelete ? null : next)
            };
        }).ToList();

    public bool IsCurrentlyOn(TweakDefinition tweak) =>
        tweak.Registry.All(r =>
        {
            if (r.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase))
            {
                var (root, sub) = RegistryHelper.ParsePath(r.Path);
                return root.OpenSubKey(sub) is not null;
            }
            return !r.Type.Equals("DELETE", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(ReadCurrent(r), r.Value, StringComparison.OrdinalIgnoreCase);
        });

    public async Task<LedgerEntry> ApplyAsync(TweakDefinition tweak)
    {
        var backupPath = await backup.BackupAsync(tweak);
        backup.Apply(tweak);
        var entry = new LedgerEntry
        {
            TweakId = tweak.Id,
            AppliedAt = DateTime.Now,
            BackupPath = backupPath,
            Status = "applied"
        };
        await ledger.RecordAsync(entry);
        return entry;
    }

    public async Task ApplyOffAsync(TweakDefinition tweak)
    {
        if (!tweak.CanToggleOff)
        {
            var existing = ledger.Find(tweak.Id);
            if (existing is null)
                throw new InvalidOperationException(
                    $"{tweak.Name} has no offValue and no backup to revert to.");
            await RevertAsync(tweak);
            return;
        }

        await backup.BackupAsync(tweak);
        backup.ApplyOff(tweak);
        await ledger.MarkRevertedAsync(tweak.Id);
    }

    public async Task RevertAsync(TweakDefinition tweak)
    {
        var entry = ledger.Find(tweak.Id)
            ?? throw new InvalidOperationException($"No ledger entry for {tweak.Id}");

        foreach (var change in tweak.Registry)
        {
            if (change.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase))
            {
                var (root, sub) = RegistryHelper.ParsePath(change.Path);
                try { root.DeleteSubKeyTree(sub, throwOnMissingSubKey: false); } catch { }
            }
        }

        var hasRegularEntries = tweak.Registry.Any(r =>
            !r.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase));
        if (hasRegularEntries)
            await backup.RevertAsync(entry.BackupPath);

        await ledger.MarkRevertedAsync(tweak.Id);
    }

    static string ReadCurrent(RegistryChange change)
    {
        try
        {
            var (root, sub) = RegistryHelper.ParsePath(change.Path);
            if (change.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase))
            {
                using var key = root.OpenSubKey(sub);
                return key is not null ? "key exists" : "(unset)";
            }
            using var key2 = root.OpenSubKey(sub);
            return key2?.GetValue(change.Name, null)?.ToString() ?? "(unset)";
        }
        catch (Exception ex)
        {
            return $"(error: {ex.Message})";
        }
    }
}
