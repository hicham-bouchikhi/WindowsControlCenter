param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

try {
    $devices = @(Get-CimInstance Win32_PnPEntity -ErrorAction Stop |
        Where-Object { $_.ConfigManagerErrorCode -ne 0 })
} catch {
    Write-Result -Status warn -Title 'Problem devices' -Summary "Couldn't query: $($_.Exception.Message)"
    return
}

if ($devices.Count -eq 0) {
    Write-Result -Status ok -Title 'Problem devices' -Summary 'All devices working.'
    return
}

$errorNames = @{
    1 = 'Not configured'; 6 = 'Not configured'; 10 = 'Device failed'
    12 = 'Cannot find driver'; 14 = 'Cannot start'; 18 = 'Missing driver'
    22 = 'Disabled'; 28 = 'No driver installed'; 31 = 'Not working'
    32 = 'Disabled'; 38 = 'Missing driver'; 39 = 'Missing driver'
    40 = 'Missing driver'; 42 = 'Duplicate'; 43 = 'Failed'
    44 = 'Failed'; 45 = 'Failed'; 46 = 'Not available'
    47 = 'Not available'; 48 = 'Not available'; 49 = 'Missing driver'
}

$details = foreach ($d in $devices) {
    $code = [int]$d.ConfigManagerErrorCode
    $err = if ($errorNames.ContainsKey($code)) { $errorNames[$code] } else { "Code $code" }
    "$($d.Name): $err"
}

Write-Result -Status warn -Title 'Problem devices' -Summary "$($devices.Count) device(s) with issues." -Details $details
