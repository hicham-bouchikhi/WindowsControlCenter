param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Location,
    [Parameter(Mandatory)][ValidateSet('enable', 'disable')][string]$Action,
    [switch]$DryRun
)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$approval = switch ($Location) {
    'HKCU\Run' { 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run' }
    'HKLM\Run' { 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run' }
    'HKLM\Run32' { 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32' }
    'HKCU\StartupFolder' { 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder' }
    'HKLM\StartupFolder' { 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder' }
    default { $null }
}

if (-not $approval) {
    Write-Result -Status fail -Title "Startup: $Name" -Summary "Unsupported location: $Location"
    return
}

$enabledBytes = [byte[]](2,0,0,0,0,0,0,0,0,0,0,0)
$disabledBytes = [byte[]](3,0,0,0,0,0,0,0,0,0,0,0)
$next = if ($Action -eq 'enable') { $enabledBytes } else { $disabledBytes }
$nextLabel = if ($Action -eq 'enable') { 'Enabled' } else { 'Disabled' }

$currentLabel = 'Enabled'
try {
    $existing = (Get-ItemProperty -Path $approval -Name $Name -ErrorAction Stop).$Name
    if ($existing -is [byte[]] -and $existing.Length -gt 0 -and ($existing[0] -band 0x01) -ne 0) {
        $currentLabel = 'Disabled'
    }
} catch {}

if ($DryRun) {
    Write-Result -Status info -Title "$Action $Name" `
        -Summary "Would $Action $Name." `
        -PlannedChanges @(@{
            kind = 'startup'
            target = "$Location\$Name"
            action = $Action
            current = $currentLabel
            next = $nextLabel
        })
    return
}

try {
    if (-not (Test-Path $approval)) { New-Item -Path $approval -Force | Out-Null }
    New-ItemProperty -Path $approval -Name $Name -PropertyType Binary -Value $next -Force | Out-Null
    Write-Result -Status ok -Title "$Action $Name" -Summary "$Name is now $($nextLabel.ToLower())."
} catch {
    Write-Result -Status fail -Title "$Action $Name" -Summary $_.Exception.Message
}
