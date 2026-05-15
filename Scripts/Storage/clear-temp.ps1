param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Format.ps1')

$paths = @($env:TEMP, "$env:WINDIR\Temp") | Sort-Object -Unique | Where-Object { Test-Path $_ }

if ($DryRun) {
    $planned = foreach ($p in $paths) {
        $items = @(Get-ChildItem -Path $p -Force -ErrorAction SilentlyContinue)
        $bytes = ($items | Measure-Object -Sum Length -ErrorAction SilentlyContinue).Sum
        [pscustomobject]@{
            kind = 'file'
            target = $p
            action = 'delete'
            current = "$($items.Count) entries, $(Format-Bytes $bytes)"
            next = '0 entries'
        }
    }
    Write-Result -Status info -Title 'Clear temp files' `
        -Summary "Would clear $($paths.Count) temp location(s)." `
        -PlannedChanges $planned
    return
}

$cleared = 0
$errors = 0
$freed = 0L
foreach ($p in $paths) {
    Get-ChildItem -Path $p -Force -ErrorAction SilentlyContinue | ForEach-Object {
        try {
            $size = if ($_.PSIsContainer) { 0 } else { $_.Length }
            Remove-Item -Path $_.FullName -Recurse -Force -ErrorAction Stop
            $cleared++
            $freed += $size
        } catch { $errors++ }
    }
}

$status = if ($errors -gt 0 -and $cleared -eq 0) { 'fail' } elseif ($errors -gt 0) { 'warn' } else { 'ok' }
$summary = "Cleared $cleared item(s), $(Format-Bytes $freed)."
if ($errors -gt 0) { $summary += " $errors locked or in-use." }
Write-Result -Status $status -Title 'Clear temp files' -Summary $summary
