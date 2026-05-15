param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Format.ps1')

try {
    $vols = @(Get-Volume -ErrorAction Stop | Where-Object { $_.DriveLetter -and $_.Size -gt 0 })
    $diskCount = @(Get-Disk -ErrorAction SilentlyContinue | Where-Object { $_.BusType -ne 'Unknown' }).Count
    if ($diskCount -lt 1) { $diskCount = $vols.Count }
} catch {
    Write-Result -Status warn -Title 'Drives' -Summary "Couldn't enumerate volumes: $($_.Exception.Message)"
    return
}

if (-not $vols) {
    Write-Result -Status warn -Title 'Drives' -Summary 'No mounted volumes found.'
    return
}

$details = foreach ($v in $vols) {
    $used = $v.Size - $v.SizeRemaining
    $pct = [math]::Round(($used / $v.Size) * 100, 0)
    $label = if ($v.FileSystemLabel) { $v.FileSystemLabel } else { '(no label)' }
    "$($v.DriveLetter): $label ($pct% used), $($v.FileSystemType)"
}

$diskLabel = if ($diskCount -eq 1) { '1 drive' } else { "$diskCount drives" }
$summary = if ($vols.Count -eq 1) {
    $v = $vols[0]
    $used = $v.Size - $v.SizeRemaining
    $worstPct = [math]::Round(($used / $v.Size) * 100, 0)
    "$diskLabel. $($v.DriveLetter): at $worstPct%"
} else {
    $worst = $vols | Sort-Object @{ Expression = { ($_.Size - $_.SizeRemaining) / $_.Size } } -Descending | Select-Object -First 1
    $worstPct = [math]::Round((($worst.Size - $worst.SizeRemaining) / $worst.Size) * 100, 0)
    "$diskLabel, $($vols.Count) volumes. Fullest: $($worst.DriveLetter): at $worstPct%"
}

$status = if ($worstPct -ge 90) { 'fail' } elseif ($worstPct -ge 80) { 'warn' } else { 'ok' }
Write-Result -Status $status -Title 'Drives' `
    -Summary $summary `
    -Details $details
