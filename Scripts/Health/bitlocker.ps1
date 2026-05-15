param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

. (Join-Path $PSScriptRoot '..\_lib\Admin.ps1')


$statusMap = @{ 0 = 'Off'; 1 = 'On'; 2 = 'Unknown' }
$conversionMap = @{
    0 = 'FullyDecrypted'
    1 = 'FullyEncrypted'
    2 = 'EncryptionInProgress'
    3 = 'DecryptionInProgress'
    4 = 'EncryptionPaused'
    5 = 'DecryptionPaused'
}

try {
    $vols = @(Get-CimInstance -Namespace 'root/cimv2/Security/MicrosoftVolumeEncryption' `
        -ClassName 'Win32_EncryptableVolume' -ErrorAction Stop)
} catch {
    if (-not (Test-IsAdmin)) {
        Write-Result -Status info -Title 'BitLocker' -Summary 'Run elevated to read BitLocker status.'
    } else {
        Write-Result -Status warn -Title 'BitLocker' -Summary 'BitLocker not available on this edition.'
    }
    return
}

if (-not $vols) {
    Write-Result -Status warn -Title 'BitLocker' -Summary 'No encryptable volumes found.'
    return
}

$details = $vols | ForEach-Object {
    $mount = $_.DriveLetter
    if (-not $mount) { $mount = '(no letter)' }
    $prot = $statusMap[[int]$_.ProtectionStatus]
    $conv = $conversionMap[[int]$_.ConversionStatus]
    "${mount}: $prot ($conv)"
}

$encrypted = @($vols | Where-Object { [int]$_.ProtectionStatus -eq 1 })

if ($encrypted.Count -eq 0) {
    Write-Result -Status warn -Title 'BitLocker' -Summary 'No volumes are encrypted.' -Details $details
} else {
    $letters = ($encrypted | ForEach-Object { $_.DriveLetter }) -join ', '
    Write-Result -Status ok -Title 'BitLocker' -Summary "Encrypted: $letters" -Details $details
}
