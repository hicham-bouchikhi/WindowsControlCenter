param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

if ($DryRun) {
    Write-Result -Status info -Title 'Flush DNS' -Summary 'Would clear the DNS resolver cache.' `
        -PlannedChanges @(@{ kind = 'command'; target = 'ipconfig'; action = '/flushdns' })
    return
}

try {
    Clear-DnsClientCache -ErrorAction Stop
    Write-Result -Status ok -Title 'Flush DNS' -Summary 'Resolver cache cleared.'
} catch {
    Write-Result -Status fail -Title 'Flush DNS' -Summary $_.Exception.Message
}
