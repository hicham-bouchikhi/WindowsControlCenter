param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $adapters = @(Get-NetAdapter -Physical -ErrorAction Stop | Where-Object Status -eq 'Up')
} catch {
    Write-Result -Status warn -Title 'Adapters' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

if ($adapters.Count -eq 0) {
    Write-Result -Status warn -Title 'Adapters' -Summary 'No active physical adapters.'
    return
}

$details = foreach ($a in $adapters) {
    $ips = @()
    try {
        $ips = @(Get-NetIPAddress -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -ErrorAction Stop |
            Where-Object { $_.IPAddress -notlike '169.254.*' } |
            Select-Object -ExpandProperty IPAddress)
    } catch {}
    $ipStr = if ($ips.Count -gt 0) { $ips -join ', ' } else { '(no IPv4)' }
    "$($a.Name) [$($a.MediaType)]: $($a.LinkSpeed), $ipStr"
}

$summary = if ($adapters.Count -eq 1) { '1 active adapter.' } else { "$($adapters.Count) active adapters." }
Write-Result -Status ok -Title 'Adapters' -Summary $summary -Details $details
