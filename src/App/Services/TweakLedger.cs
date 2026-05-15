using System.Text.Json;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

public class TweakLedger
{
    static readonly string LedgerPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WindowsControlCenter", "applied.json");

    readonly Dictionary<string, LedgerEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public event Action? Changed;

    public IReadOnlyCollection<LedgerEntry> Entries => _entries.Values;

    public async Task LoadAsync()
    {
        _entries.Clear();
        var rewriteNeeded = false;
        if (File.Exists(LedgerPath))
        {
            try
            {
                List<LedgerEntry>? loaded;
                await using (var stream = File.OpenRead(LedgerPath))
                    loaded = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.ListLedgerEntry);
                if (loaded is not null)
                {
                    foreach (var e in loaded.OrderBy(e => e.AppliedAt))
                        _entries[e.TweakId] = e;
                    rewriteNeeded = loaded.Count != _entries.Count;
                }
            }
            catch (JsonException) { }
        }
        if (rewriteNeeded) await SaveAsync();
        Changed?.Invoke();
    }

    public async Task RecordAsync(LedgerEntry entry)
    {
        _entries[entry.TweakId] = entry;
        await SaveAsync();
        Changed?.Invoke();
    }

    public async Task MarkRevertedAsync(string tweakId)
    {
        if (!_entries.TryGetValue(tweakId, out var entry)) return;
        entry.Status = "reverted";
        await SaveAsync();
        Changed?.Invoke();
    }

    public bool IsApplied(string tweakId) =>
        _entries.TryGetValue(tweakId, out var e) && e.Status == "applied";

    public LedgerEntry? Find(string tweakId) =>
        _entries.GetValueOrDefault(tweakId);

    async Task SaveAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LedgerPath)!);
        await using var stream = File.Create(LedgerPath);
        await JsonSerializer.SerializeAsync(stream, _entries.Values.ToList(), AppJsonContext.Default.ListLedgerEntry);
    }
}
