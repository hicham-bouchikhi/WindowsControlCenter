param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$reasons = [System.Collections.Generic.List[string]]::new()

if (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') {
    $reasons.Add('Component servicing has a pending reboot')
}
if (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired') {
    $reasons.Add('Windows Update has a pending reboot')
}
try {
    $sm = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager' -ErrorAction Stop
    if ($sm.PendingFileRenameOperations) { $reasons.Add('Pending file rename operations queued') }
} catch { }

if ($reasons.Count -gt 0) {
    Write-Result -Status warn -Title 'Pending reboot' -Summary 'Reboot recommended.' -Details $reasons
} else {
    Write-Result -Status ok -Title 'Pending reboot' -Summary 'No reboot needed.'
}
