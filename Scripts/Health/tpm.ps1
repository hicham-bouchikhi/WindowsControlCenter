param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

. (Join-Path $PSScriptRoot '..\_lib\Admin.ps1')

try {
    $tpm = Get-CimInstance -Namespace 'root/cimv2/Security/MicrosoftTpm' `
        -ClassName 'Win32_Tpm' -ErrorAction Stop | Select-Object -First 1
} catch {
    $tpm = $null
}

if (-not $tpm) {
    if (-not (Test-IsAdmin)) {
        Write-Result -Status info -Title 'TPM' -Summary 'Run elevated to read TPM status.'
    } else {
        Write-Result -Status fail -Title 'TPM' -Summary 'No TPM detected.'
    }
    return
}

$enabled = [bool]$tpm.IsEnabled_InitialValue
$activated = [bool]$tpm.IsActivated_InitialValue
$owned = [bool]$tpm.IsOwned_InitialValue
$spec = if ($tpm.SpecVersion) { ($tpm.SpecVersion -split ',')[0].Trim() } else { 'unknown' }

$details = @(
    "Spec: $spec",
    "Manufacturer: $($tpm.ManufacturerIdTxt)",
    "Enabled: $enabled",
    "Activated: $activated",
    "Owned: $owned"
)

if ($enabled -and $activated) {
    Write-Result -Status ok -Title 'TPM' -Summary "TPM $spec ready." -Details $details
} elseif ($tpm.IsEnabled_InitialValue -eq $null) {
    Write-Result -Status warn -Title 'TPM' -Summary 'TPM present, status unknown (try elevated).' -Details $details
} else {
    Write-Result -Status warn -Title 'TPM' -Summary 'TPM present, not ready.' -Details $details
}
