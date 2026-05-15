param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

# Capped to last 24 hours
$since = (Get-Date).AddHours(-24)
try {
    $events = @(Get-WinEvent -FilterHashtable @{ LogName = 'System'; Level = 1, 2; StartTime = $since } `
        -MaxEvents 25 -ErrorAction Stop)
} catch [System.Exception] {
    if ($_.Exception.Message -match 'No events were found') {
        Write-Result -Status ok -Title 'Event log' -Summary 'No errors in the last 24 hours.'
        return
    }
    Write-Result -Status warn -Title 'Event log' -Summary "Couldn't read System log: $($_.Exception.Message)"
    return
}

if ($events.Count -eq 0) {
    Write-Result -Status ok -Title 'Event log' -Summary 'No errors in the last 24 hours.'
    return
}

$details = foreach ($e in $events) {
    $msg = if ($e.Message) { ($e.Message -split "`n")[0].Trim() } else { '(no message)' }
    if ($msg.Length -gt 140) { $msg = $msg.Substring(0, 137) + '...' }
    "{0}  {1}/{2}  {3}" -f $e.TimeCreated.ToString('HH:mm'), $e.ProviderName, $e.Id, $msg
}

$status = if ($events.Count -ge 10) { 'warn' } else { 'info' }
Write-Result -Status $status -Title 'Event log' -Summary "$($events.Count) System error(s) in the last 24 hours." -Details $details
