param(
    [Parameter(Mandatory)][ValidateSet('Balanced', 'HighPerformance', 'PowerSaver')]
    [string]$Plan,
    [switch]$DryRun
)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$guids = @{
    Balanced = '381b4222-f694-41f0-9685-ff5bb260df2e'
    HighPerformance = '8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'
    PowerSaver = 'a1841308-3541-4fab-bc81-f71556f20b4a'
}

$targetGuid = $guids[$Plan]

try {
    $raw = powercfg /getactivescheme 2>&1
    $currentMatch = [regex]::Match($raw, '\(([^\)]+)\)\s*$')
    $currentName = if ($currentMatch.Success) { $currentMatch.Groups[1].Value } else { 'unknown' }
} catch {
    $currentName = 'unknown'
}

if ($DryRun) {
    Write-Result -Status info -Title "Power: $Plan" `
        -Summary "Would switch from $currentName to $Plan." `
        -PlannedChanges @(@{
            kind = 'power'
            target = "Power scheme"
            action = 'set'
            current = $currentName
            next = $Plan
        })
    return
}

try {
    powercfg /setactive $targetGuid 2>&1 | Out-Null
    $after = powercfg /getactivescheme 2>&1
    $afterMatch = [regex]::Match($after, '\(([^\)]+)\)\s*$')
    $afterName = if ($afterMatch.Success) { $afterMatch.Groups[1].Value } else { 'unknown' }

    Write-Result -Status ok -Title "Power: $Plan" -Summary "Switched to $afterName."
} catch {
    Write-Result -Status fail -Title "Power: $Plan" -Summary "Failed: $($_.Exception.Message)"
}
