param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')
. (Join-Path $PSScriptRoot '..\_lib\Format.ps1')

try {
    $gpus = @(Get-CimInstance -ClassName Win32_VideoController -ErrorAction Stop)
} catch {
    Write-Result -Status warn -Title 'GPU' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

# Win32_VideoController.AdapterRAM is a uint32, > 4GB wraps to 0, read DXGI's real VRAM from the registry
function Get-RealVram($pnp) {
    if (-not $pnp) { return $null }
    $key = "HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"
    $sub = Get-ChildItem -Path $key -ErrorAction SilentlyContinue | Where-Object {
        $_.GetValue('MatchingDeviceId') -and ($pnp -like "*$($_.GetValue('MatchingDeviceId').Split('\')[-1])*")
    } | Select-Object -First 1
    if ($sub) { return $sub.GetValue('HardwareInformation.qwMemorySize') }
    $null
}

$details = foreach ($g in $gpus) {
    $vramReal = Get-RealVram $g.PNPDeviceID
    $vram = if ($vramReal) { $vramReal } else { [int64]$g.AdapterRAM }
    $driver = if ($g.DriverVersion) { ", driver $($g.DriverVersion)" } else { '' }
    "$($g.Name): $(Format-Bytes $vram)$driver"
}

$summary = if ($gpus.Count -eq 1) { "1 adapter: $($gpus[0].Name)." } else { "$($gpus.Count) adapters: $($gpus[0].Name)." }
Write-Result -Status ok -Title 'GPU' -Summary $summary -Details $details
