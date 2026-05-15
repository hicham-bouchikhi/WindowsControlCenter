param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $svcs = @(Get-CimInstance -ClassName Win32_Service -ErrorAction Stop)
} catch {
    Write-Result -Status warn -Title 'Services' -Summary "Couldn't enumerate services: $($_.Exception.Message)"
    return
}

$rows = @(foreach ($s in $svcs) {
    [pscustomobject]@{
        name = $s.Name
        displayName = $s.DisplayName
        state = $s.State
        startType = $s.StartMode
        description = $s.Description
    }
})

$running = @($rows | Where-Object state -eq 'Running').Count
$payload = [ordered]@{
    status = 'info'
    title = 'Services'
    summary = "$running running of $($rows.Count) total."
    details = @()
    services = @($rows)
}
$payload | ConvertTo-Json -Compress -Depth 5
