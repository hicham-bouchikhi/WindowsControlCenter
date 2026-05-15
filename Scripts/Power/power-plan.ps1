param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $current = powercfg /getactivescheme 2>&1
} catch {
    Write-Result -Status warn -Title 'Power plan' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

$match = [regex]::Match($current, '\(([^\)]+)\)\s*$')
$planName = if ($match.Success) { $match.Groups[1].Value } else { $current.Trim() }

$guid = $null
$guidMatch = [regex]::Match($current, '([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})')
if ($guidMatch.Success) { $guid = $guidMatch.Groups[1].Value }

try {
    $all = powercfg /list 2>&1
    $plans = @($all -split "`n" | Where-Object { $_ -match '\(' } | ForEach-Object {
        $m = [regex]::Match($_, '([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})\s+\(([^\)]+)\)')
        if ($m.Success) {
            $isActive = $_ -match '\*'
            [pscustomobject]@{ Guid = $m.Groups[1].Value; Name = $m.Groups[2].Value; Active = $isActive }
        }
    })
} catch {
    $plans = @()
}

$details = foreach ($p in $plans) {
    $marker = if ($p.Active) { ' (active)' } else { '' }
    "$($p.Name)$marker"
}

if (-not $guid) {
    Write-Result -Status warn -Title 'Power plan' -Summary "Couldn't parse active plan." -Details $details
    return
}

Write-Result -Status ok -Title 'Power plan' -Summary "Active: $planName." -Details $details
