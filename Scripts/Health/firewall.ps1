param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $profiles = @(Get-NetFirewallProfile -ErrorAction Stop)
} catch {
    Write-Result -Status warn -Title 'Firewall' -Summary "Couldn't query firewall: $($_.Exception.Message)"
    return
}

$details = foreach ($p in $profiles) {
    $state = if ($p.Enabled) { 'on' } else { 'off' }
    "$($p.Name): $state"
}

$disabled = @($profiles | Where-Object { -not $_.Enabled })
$status = if ($disabled.Count -eq 0) { 'ok' } elseif ($disabled.Count -lt $profiles.Count) { 'warn' } else { 'fail' }
$summary = if ($disabled.Count -eq 0) {
    'All profiles enabled.'
} else {
    "$($disabled.Count)/$($profiles.Count) profiles disabled."
}

Write-Result -Status $status -Title 'Firewall' -Summary $summary -Details $details
