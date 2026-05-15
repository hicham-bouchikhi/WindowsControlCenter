function Write-Result {
    [CmdletBinding()]
    param(
        [ValidateSet('ok','warn','fail','info')]
        [string]$Status = 'info',
        [Parameter(Mandatory)][string]$Title,
        [string]$Summary = '',
        [string[]]$Details = @(),
        $PlannedChanges
    )
    $payload = [ordered]@{
        status = $Status
        title = $Title
        summary = $Summary
        details = @($Details)
    }
    if ($PSBoundParameters.ContainsKey('PlannedChanges')) {
        $payload.plannedChanges = $PlannedChanges
    }
    $payload | ConvertTo-Json -Compress -Depth 6
}
