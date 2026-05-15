param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $ip = (Invoke-RestMethod -Uri 'https://api.ipify.org?format=text' -TimeoutSec 5).Trim()
} catch {
    Write-Result -Status warn -Title 'Public IP + DNS server' -Summary "Couldn't reach api.ipify.org"
    return
}

$dns = @()
try {
    $dns = Get-DnsClientServerAddress -AddressFamily IPv4 |
        Where-Object ServerAddresses |
        Select-Object -ExpandProperty ServerAddresses -Unique
} catch { }

Write-Result -Status info -Title 'Public IP + DNS server' `
    -Summary "Public IP $ip" `
    -Details @("Public IP: $ip", "DNS servers: $($dns -join ', ')")
