param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Format.ps1')

try {
    $os = Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction Stop
} catch {
    Write-Result -Status warn -Title 'Memory' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

$totalKb = $os.TotalVisibleMemorySize
$freeKb = $os.FreePhysicalMemory
$total = [int64]$totalKb * 1KB
$free = [int64]$freeKb * 1KB
$used = $total - $free
$pct = [math]::Round(($used / $total) * 100, 0)

$modules = @()
try {
    $sticks = Get-CimInstance -ClassName Win32_PhysicalMemory -ErrorAction Stop
    foreach ($s in $sticks) {
        $speed = if ($s.ConfiguredClockSpeed) { $s.ConfiguredClockSpeed } else { $s.Speed }
        $modules += "$(Format-Bytes $s.Capacity) @ $speed MHz ($($s.Manufacturer -replace '\s+$',''))"
    }
} catch {}

$status = if ($pct -ge 90) { 'warn' } else { 'ok' }
$details = @("$(Format-Bytes $used) of $(Format-Bytes $total) in use") + $modules

Write-Result -Status $status -Title 'Memory' -Summary "$(Format-Bytes $used) / $(Format-Bytes $total) ($pct%)." -Details $details
