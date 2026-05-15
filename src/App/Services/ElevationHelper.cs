using System.Runtime.Versioning;
using System.Security.Principal;

namespace WindowsControlCenter.Services;

public class ElevationHelper
{
    public bool IsElevated()
    {
        if (!OperatingSystem.IsWindows()) return false;
        return IsElevatedCore();
    }

    [SupportedOSPlatform("windows")]
    static bool IsElevatedCore()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
