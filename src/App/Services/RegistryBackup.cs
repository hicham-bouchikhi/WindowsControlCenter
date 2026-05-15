using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Win32;
using WindowsControlCenter.Models;

namespace WindowsControlCenter.Services;

[SupportedOSPlatform("windows")]
public class RegistryBackup
{
    public static string BackupRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WindowsControlCenter", "Backups");

    public async Task<string> BackupAsync(TweakDefinition tweak)
    {
        Directory.CreateDirectory(BackupRoot);
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var path = Path.Combine(BackupRoot, $"{stamp}_{tweak.Id}.reg");

        await using var writer = new StreamWriter(path);
        await writer.WriteLineAsync("Windows Registry Editor Version 5.00");
        await writer.WriteLineAsync();

        foreach (var change in tweak.Registry)
        {
            var (root, sub) = RegistryHelper.ParsePath(change.Path);

            await writer.WriteLineAsync($"[{ExpandHive(change.Path)}]");

            using var key = root.OpenSubKey(sub);
            if (key is null)
            {
                await writer.WriteLineAsync("; (key did not exist before tweak applied)");
                await writer.WriteLineAsync();
                continue;
            }

            var existing = key.GetValue(change.Name, null);
            await writer.WriteLineAsync(existing is null
                ? $"\"{change.Name}\"=-"
                : FormatRegLine(change.Name, key.GetValueKind(change.Name), existing));
            await writer.WriteLineAsync();
        }

        return path;
    }

    public void Apply(TweakDefinition tweak) => Write(tweak, useOffValue: false);
    public void ApplyOff(TweakDefinition tweak) => Write(tweak, useOffValue: true);

    void Write(TweakDefinition tweak, bool useOffValue)
    {
        foreach (var change in tweak.Registry)
        {
            var (root, sub) = RegistryHelper.ParsePath(change.Path);

            // KEY type: on = create key + set value; off = delete key tree.
            if (change.Type.Equals("KEY", StringComparison.OrdinalIgnoreCase))
            {
                if (useOffValue)
                {
                    try { root.DeleteSubKeyTree(sub, throwOnMissingSubKey: false); } catch { }
                }
                else
                {
                    using var key = root.CreateSubKey(sub, writable: true);
                    key?.SetValue(change.Name, change.Value ?? "", RegistryValueKind.String);
                }
                continue;
            }

            if (change.Type.Equals("DELETE", StringComparison.OrdinalIgnoreCase))
            {
                using var k = root.OpenSubKey(sub, writable: true);
                k?.DeleteValue(change.Name, throwOnMissingValue: false);
                continue;
            }

            var raw = useOffValue ? change.OffValue : change.Value;
            if (raw is null) continue;

            using var key2 = root.CreateSubKey(sub, writable: true)
                ?? throw new InvalidOperationException($"Could not open {change.Path}");

            var kind = ParseKind(change.Type);
            object value = kind switch
            {
                RegistryValueKind.DWord => int.Parse(raw),
                RegistryValueKind.QWord => long.Parse(raw),
                RegistryValueKind.MultiString => raw.Split('|'),
                RegistryValueKind.Binary => Convert.FromHexString(raw.Replace(" ", "")),
                _ => raw
            };
            key2.SetValue(change.Name, value, kind);
        }
    }

    public async Task RevertAsync(string backupPath)
    {
        if (!File.Exists(backupPath))
            throw new FileNotFoundException("Backup .reg missing", backupPath);

        var psi = new ProcessStartInfo("reg.exe", $"import \"{backupPath}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        using var proc = Process.Start(psi)!;
        await proc.WaitForExitAsync();
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"reg import failed (exit {proc.ExitCode})");
    }

    static RegistryValueKind ParseKind(string kind) => kind.ToUpperInvariant() switch
    {
        "DWORD" => RegistryValueKind.DWord,
        "QWORD" => RegistryValueKind.QWord,
        "SZ" or "STRING" => RegistryValueKind.String,
        "EXPAND_SZ" => RegistryValueKind.ExpandString,
        "MULTI_SZ" => RegistryValueKind.MultiString,
        "BINARY" => RegistryValueKind.Binary,
        _ => RegistryValueKind.String
    };

    static string FormatRegLine(string name, RegistryValueKind kind, object value) => kind switch
    {
        RegistryValueKind.DWord => $"\"{name}\"=dword:{(int)value:x8}",
        RegistryValueKind.QWord => $"\"{name}\"=hex(b):{Hex(BitConverter.GetBytes((long)value))}",
        RegistryValueKind.String => $"\"{name}\"=\"{Escape((string)value)}\"",
        RegistryValueKind.ExpandString => $"\"{name}\"=hex(2):{Hex(System.Text.Encoding.Unicode.GetBytes((string)value + "\0"))}",
        RegistryValueKind.MultiString => $"\"{name}\"=hex(7):{Hex(MultiBytes((string[])value))}",
        RegistryValueKind.Binary => $"\"{name}\"=hex:{Hex((byte[])value)}",
        _ => $"; {name} (unsupported kind {kind})"
    };

    static string ExpandHive(string path) => path.Split('\\', 2)[0].ToUpperInvariant() switch
    {
        "HKCU" => "HKEY_CURRENT_USER\\" + path.Split('\\', 2)[1],
        "HKLM" => "HKEY_LOCAL_MACHINE\\" + path.Split('\\', 2)[1],
        "HKCR" => "HKEY_CLASSES_ROOT\\" + path.Split('\\', 2)[1],
        "HKU" => "HKEY_USERS\\" + path.Split('\\', 2)[1],
        _ => path
    };

    static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace('-', ',').ToLowerInvariant();

    static byte[] MultiBytes(string[] strings)
    {
        var enc = System.Text.Encoding.Unicode;
        using var ms = new MemoryStream();
        foreach (var s in strings) ms.Write(enc.GetBytes(s + "\0"));
        ms.Write(enc.GetBytes("\0"));
        return ms.ToArray();
    }
}
