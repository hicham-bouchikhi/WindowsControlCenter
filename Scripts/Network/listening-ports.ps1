param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $conns = Get-NetTCPConnection -State Listen -ErrorAction Stop
} catch {
    Write-Result -Status warn -Title 'Listening ports' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

# Cache process names; one Get-Process call per pid is slow with hundreds of listeners
$procs = @{}
foreach ($p in Get-Process -ErrorAction SilentlyContinue) { $procs[$p.Id] = $p.ProcessName }

$rows = $conns |
    Where-Object { $_.LocalAddress -ne '::' -or $_.LocalPort } |
    Sort-Object LocalPort -Unique |
    Sort-Object LocalPort

$details = foreach ($c in $rows) {
    $name = if ($procs.ContainsKey([int]$c.OwningProcess)) { $procs[[int]$c.OwningProcess] } else { 'unknown' }
    "{0,-5} {1} (pid {2})" -f $c.LocalPort, $name, $c.OwningProcess
}

$count = @($rows).Count
Write-Result -Status info -Title 'Listening ports' -Summary "$count TCP listener(s)." -Details $details
