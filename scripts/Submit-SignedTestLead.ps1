[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Email,
    [ValidateSet('webhook','website-form')][string]$Source = 'webhook',
    [ValidatePattern('^[A-Za-z0-9_-]{1,96}$')][string]$EventId = ([guid]::NewGuid().ToString('N')),
    [switch]$Async
)
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$workflow = Get-UatSignedWorkflow
if (-not $workflow) { throw 'Initialize the Summit signed workflow first.' }
$organization = [guid]'88bb02fd-c9aa-4c5f-bec7-000000000001'
$key = [Convert]::FromBase64String((Get-UatIntakeSecret $Source))
$body = [Text.Encoding]::UTF8.GetBytes((@{ name = $Name; email = $Email } | ConvertTo-Json -Compress))
$sha = [Security.Cryptography.SHA256]::Create()
$hmac = [Security.Cryptography.HMACSHA256]::new($key)
try {
    $stamp = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString([Globalization.CultureInfo]::InvariantCulture)
    $digest = [BitConverter]::ToString($sha.ComputeHash($body)).Replace('-', '')
    $canonical = @($organization.ToString('N'), $workflow.ToString('N'), $Source, $stamp, $EventId, $digest) -join [char]10
    $signature = [BitConverter]::ToString($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($canonical))).Replace('-', '')
    $headers = @{ 'X-Virixa-Event' = $EventId; 'X-Virixa-Timestamp' = $stamp; 'X-Virixa-Signature' = $signature }
    if ($Async) { $headers.Prefer = 'respond-async' }
    $url = "$(Get-UatApiUrl)/api/organizations/$organization/leadops/workflows/$workflow/intake/$Source"
    Invoke-RestMethod -Method Post -Uri $url -Headers $headers -ContentType 'application/json' -Body $body -TimeoutSec 30
} finally {
    $sha.Dispose()
    $hmac.Dispose()
    [Array]::Clear($key, 0, $key.Length)
}


