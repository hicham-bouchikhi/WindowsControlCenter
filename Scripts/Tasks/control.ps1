param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$TaskPath,
    [Parameter(Mandatory)][ValidateSet('enable', 'disable', 'run')][string]$Action,
    [switch]$DryRun
)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $task = Get-ScheduledTask -TaskPath $TaskPath -TaskName $Name -ErrorAction Stop
} catch {
    Write-Result -Status fail -Title "Task: $Name" -Summary "Not found: $($_.Exception.Message)"
    return
}

if ($DryRun) {
    $next = switch ($Action) {
        'enable'  { 'Ready' }
        'disable' { 'Disabled' }
        'run'     { 'Running' }
    }
    Write-Result -Status info -Title "$Action $Name" `
        -Summary "Would $Action $($task.TaskName)." `
        -PlannedChanges @(@{
            kind = 'task'
            target = $Name
            action = $Action
            current = $task.State.ToString()
            next = $next
        })
    return
}

try {
    switch ($Action) {
        'enable'  { Enable-ScheduledTask -TaskPath $TaskPath -TaskName $Name -ErrorAction Stop | Out-Null }
        'disable' { Disable-ScheduledTask -TaskPath $TaskPath -TaskName $Name -ErrorAction Stop | Out-Null }
        'run'     { Start-ScheduledTask -TaskPath $TaskPath -TaskName $Name -ErrorAction Stop }
    }
    $after = (Get-ScheduledTask -TaskPath $TaskPath -TaskName $Name -ErrorAction Stop).State
    Write-Result -Status ok -Title "$Action $Name" -Summary "$Name is now $after."
} catch {
    Write-Result -Status fail -Title "$Action $Name" -Summary $_.Exception.Message
}
