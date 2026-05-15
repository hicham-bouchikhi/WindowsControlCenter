param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$paths = @($env:TEMP, "$env:WINDIR\Temp")
$total = 0L
$details = foreach ($p in $paths) {
    if (-not (Test-Path $p)) { continue }
    $size = (Get-ChildItem -Path $p -Recurse -Force -ErrorAction SilentlyContinue |
        Measure-Object -Property Length -Sum).Sum
    if ($null -eq $size) { $size = 0 }
    $total += $size
    '{0}: {1:N1} MB' -f $p, ($size / 1MB)
}

$mb = [math]::Round($total / 1MB, 1)
$status = if ($mb -gt 2048) { 'warn' } else { 'info' }
Write-Result -Status $status -Title 'Temp files' -Summary ('{0} MB across temp folders.' -f $mb) -Details $details
