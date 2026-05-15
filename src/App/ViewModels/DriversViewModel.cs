using WindowsControlCenter.Services;

namespace WindowsControlCenter.ViewModels;

[Page("Drivers", SortOrder = 15)]
public class DriversViewModel(ScriptRunner runner) : CheckTilePageViewModel(runner,
[
    ("Health/problem-devices.ps1", "Problem devices")
]);
