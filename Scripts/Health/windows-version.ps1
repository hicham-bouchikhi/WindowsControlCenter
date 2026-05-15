param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$cv = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
$build = [int]$cv.CurrentBuildNumber
$ubr = [int]$cv.UBR
$fullBuild = "$build.$ubr"

# Registry ProductName still says "Windows 10" on Windows 11, so use build number
$edition = $cv.EditionID
$family = if ($build -ge 22000) { 'Windows 11' } else { 'Windows 10' }
$productName = "$family $edition"

Write-Result -Status ok -Title 'Windows version' `
    -Summary "$productName $($cv.DisplayVersion) ($fullBuild)" `
    -Details @("Edition: $edition", "Build: $fullBuild", "Release: $($cv.DisplayVersion)")
