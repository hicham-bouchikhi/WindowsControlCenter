param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $disks = @(Get-PhysicalDisk -ErrorAction Stop)
} catch {
    Write-Result -Status warn -Title 'Disk health' -Summary 'Storage cmdlets unavailable.'
    return
}

$details = $disks | ForEach-Object { "$($_.FriendlyName): $($_.HealthStatus) ($($_.MediaType))" }
$bad = @($disks | Where-Object HealthStatus -ne 'Healthy')

if ($disks.Count -eq 0) {
    Write-Result -Status warn -Title 'Disk health' -Summary 'No physical disks reported.'
} elseif ($bad.Count -gt 0) {
    $summary = if ($disks.Count -eq 1) { 'Disk reporting issues.' } else { "$($bad.Count)/$($disks.Count) disks reporting issues." }
    Write-Result -Status fail -Title 'Disk health' -Summary $summary -Details $details
} else {
    $summary = if ($disks.Count -eq 1) { 'Disk is healthy.' } else { "All $($disks.Count) disks healthy." }
    Write-Result -Status ok -Title 'Disk health' -Summary $summary -Details $details
}
