param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $s = Get-MpComputerStatus -ErrorAction Stop
} catch {
    Write-Result -Status warn -Title 'Defender' -Summary 'Defender cmdlets unavailable (third-party AV?).'
    return
}

$sigAge = [math]::Round(((Get-Date) - $s.AntivirusSignatureLastUpdated).TotalDays, 1)
$details = @(
    "Real-time protection: $($s.RealTimeProtectionEnabled)",
    "Signatures: $($s.AntivirusSignatureVersion) ($sigAge days old)",
    "Tamper protection: $($s.IsTamperProtected)"
)

if (-not $s.RealTimeProtectionEnabled) {
    Write-Result -Status warn -Title 'Defender' -Summary 'Real-time protection is off.' -Details $details
} elseif ($sigAge -gt 3) {
    Write-Result -Status warn -Title 'Defender' -Summary 'Signatures are out of date.' -Details $details
} else {
    Write-Result -Status ok -Title 'Defender' -Summary 'Real-time on, signatures current.' -Details $details
}
