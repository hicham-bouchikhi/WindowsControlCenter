param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

function Get-ApprovalKey {
    param([string]$Location)
    switch ($Location) {
        'HKCU\Run'           { 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run' }
        'HKLM\Run'           { 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run' }
        'HKLM\Run32'         { 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32' }
        'HKCU\StartupFolder' { 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder' }
        'HKLM\StartupFolder' { 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder' }
        default              { $null }
    }
}

function Test-Enabled {
    param([string]$Key, [string]$Name)
    if (-not $Key) { return $true }
    try {
        $bytes = (Get-ItemProperty -Path $Key -Name $Name -ErrorAction Stop).$Name
        if ($bytes -is [byte[]] -and $bytes.Length -gt 0) {
            return ($bytes[0] -band 0x01) -eq 0
        }
    } catch {}
    return $true
}

try {
    $raw = @(Get-CimInstance -ClassName Win32_StartupCommand -ErrorAction Stop)
} catch {
    Write-Result -Status warn -Title 'Startup apps' -Summary "Couldn't enumerate: $($_.Exception.Message)"
    return
}

$rows = @(foreach ($i in $raw) {
    $loc = $i.Location
    $location =
        if     ($loc -like 'HKU\*' -and $loc -like '*Run')   { 'HKCU\Run' }
        elseif ($loc -like 'HKLM\*Wow6432Node*Run')          { 'HKLM\Run32' }
        elseif ($loc -like 'HKLM\*Run')                      { 'HKLM\Run' }
        elseif ($loc -eq 'Startup')                          { 'HKCU\StartupFolder' }
        elseif ($loc -eq 'Common Startup')                   { 'HKLM\StartupFolder' }
        else                                                 { $loc }

    [pscustomobject]@{
        name = $i.Name
        location = $location
        command = $i.Command
        enabled = Test-Enabled -Key (Get-ApprovalKey $location) -Name $i.Name
    }
})

$rows = @($rows | Sort-Object name)
$enabled = @($rows | Where-Object enabled).Count

$payload = [ordered]@{
    status = 'info'
    title = 'Startup apps'
    summary = "$enabled enabled of $($rows.Count) total."
    details = @()
    startup = $rows
}
$payload | ConvertTo-Json -Compress -Depth 5
