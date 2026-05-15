param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][ValidateSet('start', 'stop', 'restart')][string]$Action,
    [switch]$DryRun
)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $svc = Get-Service -Name $Name -ErrorAction Stop
} catch {
    Write-Result -Status fail -Title "Service: $Name" -Summary "Not found: $($_.Exception.Message)"
    return
}

if ($DryRun) {
    $next = switch ($Action) {
        'start' { 'Running' }
        'stop' { 'Stopped' }
        'restart' { 'Running (restarted)' }
    }
    $planned = ,([pscustomobject]@{
        kind = 'service'
        target = $Name
        action = $Action
        current = $svc.Status.ToString()
        next = $next
    })
    Write-Result -Status info -Title "$Action $Name" `
        -Summary "Would $Action $($svc.DisplayName)." `
        -PlannedChanges $planned
    return
}

try {
    switch ($Action) {
        'start' { Start-Service -Name $Name -ErrorAction Stop }
        'stop' { Stop-Service -Name $Name -Force -ErrorAction Stop }
        'restart' { Restart-Service -Name $Name -Force -ErrorAction Stop }
    }
    $after = (Get-Service -Name $Name).Status
    Write-Result -Status ok -Title "$Action $Name" -Summary "$($svc.DisplayName) is now $after."
} catch {
    Write-Result -Status fail -Title "$Action $Name" -Summary "$($_.Exception.Message)"
}
