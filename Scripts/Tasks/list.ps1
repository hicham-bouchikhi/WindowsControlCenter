param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $tasks = @(Get-ScheduledTask -ErrorAction Stop |
        Where-Object { $_.TaskPath -notlike '\Microsoft\*' })
} catch {
    Write-Result -Status warn -Title 'Scheduled tasks' -Summary "Couldn't enumerate: $($_.Exception.Message)"
    return
}

$rows = @(foreach ($t in $tasks) {
    $info = $t | Get-ScheduledTaskInfo -ErrorAction SilentlyContinue
    $lastRun = if ($info.LastRunTime -and $info.LastRunTime -gt [datetime]::MinValue) {
        $info.LastRunTime.ToString('yyyy-MM-dd HH:mm')
    } else { $null }
    [pscustomobject]@{
        name = $t.TaskName
        taskPath = $t.TaskPath
        state = $t.State.ToString()
        description = $t.Description
        lastRunTime = $lastRun
    }
})

$running = @($rows | Where-Object state -eq 'Running').Count

$payload = [ordered]@{
    status = 'info'
    title = 'Scheduled tasks'
    summary = "$running running of $($rows.Count) total (non-Microsoft)."
    details = @()
    tasks = @($rows)
}
$payload | ConvertTo-Json -Compress -Depth 5
