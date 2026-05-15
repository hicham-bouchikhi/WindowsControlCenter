param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Format.ps1')

try {
    $shell = New-Object -ComObject Shell.Application
    $bin = $shell.NameSpace(0xA)
    if (-not $bin) {
        Write-Result -Status info -Title 'Recycle Bin' -Summary 'Empty.'
        return
    }
    $items = @($bin.Items())
    $total = 0L
    foreach ($i in $items) { $total += [int64]$i.Size }
} catch {
    Write-Result -Status warn -Title 'Recycle Bin' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

if ($items.Count -eq 0) {
    Write-Result -Status info -Title 'Recycle Bin' -Summary 'Empty.'
    return
}

$status = if ($total -gt 5GB) { 'warn' } else { 'info' }
Write-Result -Status $status -Title 'Recycle Bin' -Summary "$($items.Count) item(s), $(Format-Bytes $total)."
