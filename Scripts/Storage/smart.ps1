param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $disks = @(Get-PhysicalDisk -ErrorAction Stop)
} catch {
    Write-Result -Status warn -Title 'SMART' -Summary "Storage cmdlets unavailable: $($_.Exception.Message)"
    return
}

if (-not $disks) {
    Write-Result -Status warn -Title 'SMART' -Summary 'No physical disks reported.'
    return
}

$details = foreach ($d in $disks) {
    $line = "$($d.FriendlyName) ($($d.MediaType)): $($d.HealthStatus), $($d.OperationalStatus)"
    try {
        $rc = $d | Get-StorageReliabilityCounter -ErrorAction Stop
        $extras = @()
        if ($null -ne $rc.Temperature -and $rc.Temperature -gt 0) { $extras += "$($rc.Temperature)C" }
        if ($null -ne $rc.Wear) { $extras += "wear $($rc.Wear)%" }
        if ($null -ne $rc.PowerOnHours -and $rc.PowerOnHours -gt 0) { $extras += "$($rc.PowerOnHours)h on" }
        if ($null -ne $rc.ReadErrorsUncorrected -and $rc.ReadErrorsUncorrected -gt 0) { $extras += "$($rc.ReadErrorsUncorrected) read errors" }
        if ($extras.Count -gt 0) { $line += " (" + ($extras -join ', ') + ")" }
    } catch {}
    $line
}

$bad = @($disks | Where-Object { $_.HealthStatus -ne 'Healthy' })
$status = if ($bad.Count -gt 0) { 'fail' } else { 'ok' }
$summary = if ($disks.Count -eq 1) {
    if ($bad.Count -gt 0) { 'Disk reports issues.' } else { 'Disk is healthy.' }
} else {
    if ($bad.Count -gt 0) { "$($bad.Count)/$($disks.Count) disks report issues." } else { "All $($disks.Count) disks healthy." }
}

Write-Result -Status $status -Title 'SMART' -Summary $summary -Details $details
