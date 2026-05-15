param([switch]$DryRun)
. (Join-Path $PSScriptRoot '..\_lib\Result.ps1')

$domains = @('google.com','wikipedia.org','cloudflare.com','github.com','microsoft.com')
$publicResolvers = [ordered]@{ Cloudflare = '1.1.1.1'; Google = '8.8.8.8' }
$warnThresholdMs = 30

function Measure-Resolve($domain, $server) {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        if ($server) {
            $null = Resolve-DnsName -Name $domain -Server $server -DnsOnly -QuickTimeout -ErrorAction Stop
        } else {
            $null = Resolve-DnsName -Name $domain -DnsOnly -QuickTimeout -ErrorAction Stop
        }
        [pscustomobject]@{ ok = $true; ms = $sw.Elapsed.TotalMilliseconds }
    } catch {
        [pscustomobject]@{ ok = $false; ms = $sw.Elapsed.TotalMilliseconds }
    }
    $sw.Stop()
}

function Summarize($results) {
    $ok = @($results | Where-Object { $_.ok }).Count
    $avg = if ($ok -gt 0) {
        [math]::Round((($results | Where-Object { $_.ok }) | Measure-Object -Property ms -Average).Average, 0)
    } else { 0 }
    [pscustomobject]@{ ok = $ok; avgMs = $avg }
}

$default = $domains | ForEach-Object { Measure-Resolve $_ $null }
$publicResults = @{}
foreach ($name in $publicResolvers.Keys) {
    $publicResults[$name] = $domains | ForEach-Object { Measure-Resolve $_ $publicResolvers[$name] }
}

$defaultSummary = Summarize $default
$details = @("Default DNS: $($defaultSummary.ok)/$($domains.Count) ok, $($defaultSummary.avgMs) ms avg")
$publicSummaries = @{}
foreach ($name in $publicResults.Keys) {
    $s = Summarize $publicResults[$name]
    $publicSummaries[$name] = $s
    $details += "$name ($($publicResolvers[$name])): $($s.ok)/$($domains.Count) ok, $($s.avgMs) ms avg"
}

if ($defaultSummary.ok -lt $domains.Count) {
    Write-Result -Status fail -Title 'DNS health' `
        -Summary "Default DNS failed $($domains.Count - $defaultSummary.ok)/$($domains.Count) lookups." `
        -Details $details
    return
}

$bestPublic = ($publicSummaries.Values | Where-Object { $_.ok -gt 0 } | Measure-Object -Property avgMs -Minimum).Minimum
$delta = $defaultSummary.avgMs - $bestPublic

if ($delta -gt $warnThresholdMs) {
    Write-Result -Status warn -Title 'DNS health' `
        -Summary "Default DNS is $([math]::Round($delta,0)) ms slower than the fastest public resolver." `
        -Details $details
} else {
    Write-Result -Status ok -Title 'DNS health' `
        -Summary "Default DNS: $($defaultSummary.avgMs) ms avg (vs $bestPublic ms public best)." `
        -Details $details
}
