param(
    [Parameter(Mandatory)][ValidateSet('Cloudflare', 'Google', 'Quad9', 'AdGuard', 'DHCP')]
    [string]$Profile,
    [switch]$DryRun
)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$profiles = @{
    Cloudflare = @('1.1.1.1', '1.0.0.1')
    Google = @('8.8.8.8', '8.8.4.4')
    Quad9 = @('9.9.9.9', '149.112.112.112')
    AdGuard = @('94.140.14.14', '94.140.15.15')
    DHCP = @()
}

$target = $profiles[$Profile]

try {
    $adapters = @(Get-NetAdapter -Physical -ErrorAction Stop | Where-Object Status -eq 'Up')
} catch {
    Write-Result -Status warn -Title "DNS: $Profile" -Summary "Couldn't enumerate adapters: $($_.Exception.Message)"
    return
}

if ($adapters.Count -eq 0) {
    Write-Result -Status warn -Title "DNS: $Profile" -Summary 'No active physical adapters.'
    return
}

if ($DryRun) {
    $planned = foreach ($a in $adapters) {
        $current = (Get-DnsClientServerAddress -InterfaceIndex $a.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue).ServerAddresses
        $currentStr = if ($current) { $current -join ', ' } else { '(DHCP)' }
        $nextStr = if ($target.Count -gt 0) { $target -join ', ' } else { '(DHCP)' }
        [pscustomobject]@{
            kind = 'dns'
            target = $a.Name
            action = 'set'
            current = $currentStr
            next = $nextStr
        }
    }
    Write-Result -Status info -Title "DNS: $Profile" `
        -Summary "Would update DNS on $($adapters.Count) adapter(s)." `
        -PlannedChanges $planned
    return
}

$changed = 0
$errors = 0
foreach ($a in $adapters) {
    try {
        if ($target.Count -eq 0) {
            Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ResetServerAddresses -ErrorAction Stop
        } else {
            Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ServerAddresses $target -ErrorAction Stop
        }
        $changed++
    } catch { $errors++ }
}

try { Clear-DnsClientCache -ErrorAction SilentlyContinue } catch {}

$status = if ($errors -gt 0 -and $changed -eq 0) { 'fail' } elseif ($errors -gt 0) { 'warn' } else { 'ok' }
$summary = "DNS set to $Profile on $changed adapter(s)."
if ($errors -gt 0) { $summary += " $errors failed (run elevated)." }
Write-Result -Status $status -Title "DNS: $Profile" -Summary $summary
