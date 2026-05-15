param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $session = New-Object -ComObject Microsoft.Update.Session
    $result = $session.CreateUpdateSearcher().Search("IsInstalled=0 and Type='Software' and IsHidden=0")
} catch {
    Write-Result -Status warn -Title 'Windows Update' -Summary "Couldn't query update agent: $($_.Exception.Message)"
    return
}

$count = $result.Updates.Count
if ($count -eq 0) {
    Write-Result -Status ok -Title 'Windows Update' -Summary 'No pending updates.'
} else {
    $titles = @($result.Updates) | Select-Object -First 5 -ExpandProperty Title
    $verdict = if ($count -ge 5) { 'warn' } else { 'info' }
    Write-Result -Status $verdict -Title 'Windows Update' -Summary "$count pending updates." -Details $titles
}
