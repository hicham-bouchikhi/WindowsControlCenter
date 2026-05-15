param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $cpu = Get-CimInstance -ClassName Win32_Processor -ErrorAction Stop | Select-Object -First 1
} catch {
    Write-Result -Status warn -Title 'CPU' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

$name = ($cpu.Name -replace '\s+', ' ').Trim()
$cores = $cpu.NumberOfCores
$threads = $cpu.NumberOfLogicalProcessors
$load = [int]$cpu.LoadPercentage

$status = if ($load -ge 90) { 'warn' } else { 'ok' }
$details = @(
    "Cores: $cores, threads: $threads",
    "Base clock: $([math]::Round($cpu.MaxClockSpeed / 1000, 2)) GHz",
    "Socket: $($cpu.SocketDesignation)"
)

Write-Result -Status $status -Title 'CPU' -Summary "$name, $load% load." -Details $details
