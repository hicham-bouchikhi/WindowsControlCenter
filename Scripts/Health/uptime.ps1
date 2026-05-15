param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$uptime = (Get-Date) - (Get-CimInstance Win32_OperatingSystem).LastBootUpTime
$days = [math]::Floor($uptime.TotalDays)
$status = if ($days -ge 7) { 'warn' } else { 'ok' }

Write-Result -Status $status -Title 'Uptime' `
    -Summary "$days day(s), $($uptime.Hours)h $($uptime.Minutes)m since last boot."
