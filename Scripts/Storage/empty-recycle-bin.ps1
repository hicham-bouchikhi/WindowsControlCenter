param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Format.ps1')

try {
    $shell = New-Object -ComObject Shell.Application
    $bin = $shell.NameSpace(0xA)
    $items = @($bin.Items())
    $total = 0L
    foreach ($i in $items) { $total += [int64]$i.Size }
} catch {
    Write-Result -Status fail -Title 'Empty Recycle Bin' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

if ($items.Count -eq 0) {
    Write-Result -Status info -Title 'Empty Recycle Bin' -Summary 'Already empty.'
    return
}

if ($DryRun) {
    $planned = ,([pscustomobject]@{
        kind = 'file'
        target = 'Recycle Bin'
        action = 'delete'
        current = "$($items.Count) item(s), $(Format-Bytes $total)"
        next = '0 items'
    })
    Write-Result -Status info -Title 'Empty Recycle Bin' `
        -Summary "Would permanently delete $($items.Count) item(s) totalling $(Format-Bytes $total)." `
        -PlannedChanges $planned
    return
}

try {
    Clear-RecycleBin -Force -ErrorAction Stop
    Write-Result -Status ok -Title 'Empty Recycle Bin' -Summary "Removed $($items.Count) item(s), $(Format-Bytes $total)."
} catch {
    Write-Result -Status fail -Title 'Empty Recycle Bin' -Summary "Failed: $($_.Exception.Message)"
}
