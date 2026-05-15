param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $lic = Get-CimInstance -ClassName SoftwareLicensingProduct -ErrorAction Stop |
        Where-Object { $_.PartialProductKey -and $_.Name -like '*Windows*' } |
        Select-Object -First 1
} catch {
    Write-Result -Status fail -Title 'Activation' -Summary $_.Exception.Message
    return
}

if (-not $lic) {
    Write-Result -Status warn -Title 'Activation' -Summary 'No active Windows license found.'
    return
}

$statusMap = @{ 0 = 'Unlicensed'; 1 = 'Licensed'; 2 = 'OOBE grace'; 3 = 'OOT grace'; 4 = 'Non-genuine grace'; 5 = 'Notification' }
$verdict = if ($lic.LicenseStatus -eq 1) { 'ok' } else { 'warn' }
Write-Result -Status $verdict -Title 'Activation' -Summary "$($statusMap[[int]$lic.LicenseStatus]): $($lic.Name)"
