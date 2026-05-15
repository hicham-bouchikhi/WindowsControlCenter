param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$candidates = @(Get-NetAdapter -Physical -ErrorAction SilentlyContinue | Where-Object { $_.InterfaceDescription -match 'Wireless|Wi-?Fi|WLAN|802\.11|Intel.*(AX|AC)|Realtek.*WiFi|Broadcom.*802|Qualcomm|MediaTek' -or $_.Name -match 'Wi-?Fi|Wireless|WLAN' -or "$($_.MediaType)" -match '802\.11|Wireless|Wi-?Fi' })
$wifi = @($candidates | Where-Object Status -eq 'Up' | Select-Object -First 1)[0]
if (-not $wifi) { $wifi = @($candidates | Select-Object -First 1)[0] }

if (-not $wifi) {
    Write-Result -Status info -Title 'Wi-Fi' -Summary 'No Wi-Fi adapter found.'
    return
}

if ($wifi.Status -eq 'Disabled') {
    Write-Result -Status info -Title 'Wi-Fi' -Summary "Adapter '$($wifi.Name)' is disabled."
    return
}
if ($wifi.Status -ne 'Up') {
    Write-Result -Status warn -Title 'Wi-Fi' -Summary "Adapter '$($wifi.Name)' is $($wifi.Status)."
    return
}

$profile = @(Get-NetConnectionProfile -InterfaceIndex $wifi.ifIndex -ErrorAction SilentlyContinue)[0]
$ssid = $profile.Name
if (-not $ssid) {
    Write-Result -Status warn -Title 'Wi-Fi' -Summary 'Connected but no network profile.'
    return
}

$details = @(
    "Adapter: $($wifi.Name) ($($wifi.LinkSpeed))"
)

$signal = $null
try {
    $wlan = Get-NetAdapterAdvancedProperty -Name $wifi.Name -DisplayName 'Signal Strength' -ErrorAction SilentlyContinue
    if ($wlan) { $signal = "$($wlan.DisplayValue)%"; $details += "Signal: $signal" }
} catch {}

$status = 'ok'
if ($signal -match '(\d+)%' -and [int]$Matches[1] -lt 40) { $status = 'warn' }

$summary = "$ssid ($($wifi.LinkSpeed))"
if ($signal) { $summary += ", $signal" }

Write-Result -Status $status -Title 'Wi-Fi' -Summary $summary -Details $details
