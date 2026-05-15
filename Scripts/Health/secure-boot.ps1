param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Admin.ps1')


$uefi = $false
try {
    $uefi = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\SecureBoot\State' -ErrorAction Stop).UEFISecureBootEnabled
} catch {
    Write-Result -Status warn -Title 'Secure Boot' -Summary 'Not available on this firmware.'
    return
}

if ($null -eq $uefi) {
    Write-Result -Status warn -Title 'Secure Boot' -Summary 'Status unknown.'
    return
}

if ([int]$uefi -eq 1) {
    Write-Result -Status ok -Title 'Secure Boot' -Summary 'Enabled.'
} else {
    Write-Result -Status warn -Title 'Secure Boot' -Summary 'Disabled.'
}
