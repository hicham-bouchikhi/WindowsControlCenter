using System.Runtime.Versioning;
using Microsoft.Win32;

namespace WindowsControlCenter.Services;

[SupportedOSPlatform("windows")]
public static class RegistryHelper
{
    public static (RegistryKey root, string sub) ParsePath(string path)
    {
        var parts = path.Split('\\', 2);
        if (parts.Length != 2) throw new ArgumentException($"Invalid registry path: {path}");

        var root = parts[0].ToUpperInvariant() switch
        {
            "HKCU" or "HKEY_CURRENT_USER" => Registry.CurrentUser,
            "HKLM" or "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
            "HKCR" or "HKEY_CLASSES_ROOT" => Registry.ClassesRoot,
            "HKU" or "HKEY_USERS" => Registry.Users,
            _ => throw new ArgumentException($"Unsupported hive: {parts[0]}")
        };
        return (root, parts[1]);
    }
}
