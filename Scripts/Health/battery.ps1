param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $batt = Get-CimInstance -ClassName Win32_Battery -ErrorAction Stop | Select-Object -First 1
} catch {
    Write-Result -Status info -Title 'Battery' -Summary 'No battery detected.'
    return
}

if (-not $batt) {
    Write-Result -Status info -Title 'Battery' -Summary 'No battery detected.'
    return
}

$design = $null
$full = $null
try {
    $static = Get-CimInstance -Namespace root\wmi -ClassName BatteryStaticData -ErrorAction Stop | Select-Object -First 1
    $design = $static.DesignedCapacity
} catch {}
try {
    $fcc = Get-CimInstance -Namespace root\wmi -ClassName BatteryFullChargedCapacity -ErrorAction Stop | Select-Object -First 1
    $full = $fcc.FullChargedCapacity
} catch {}

$wear = $null
if ($design -and $full -and $design -gt 0) {
    $wear = [math]::Round((1 - ($full / $design)) * 100, 1)
}

$statusMap = @{ 1 = 'Discharging'; 2 = 'AC'; 3 = 'Fully charged'; 4 = 'Low'; 5 = 'Critical'; 6 = 'Charging'; 7 = 'Charging+High'; 8 = 'Charging+Low'; 9 = 'Charging+Critical' }
$state = $statusMap[[int]$batt.BatteryStatus]
$charge = [int]$batt.EstimatedChargeRemaining

$details = @("State: $state", "Charge: $charge%")
if ($design) { $details += "Design capacity: $design mWh" }
if ($full) { $details += "Full-charge capacity: $full mWh" }

$status = if ($null -ne $wear -and $wear -ge 30) { 'warn' } else { 'ok' }
$summary = if ($null -ne $wear) {
    "$state, $charge%. Wear: $wear%."
} else {
    "$state, $charge%."
}

Write-Result -Status $status -Title 'Battery' -Summary $summary -Details $details
