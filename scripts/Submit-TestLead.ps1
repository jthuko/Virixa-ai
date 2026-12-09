[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Email,
    [string]$Workflow = 'UAT / Deterministic qualification',
    [string]$OperationKey = ([guid]::NewGuid().ToString('N')),
    [switch]$Async
)
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$session = New-UatSession
$url = Get-UatApiUrl
$organizations = Invoke-RestMethod -Uri "$url/api/organizations" -WebSession $session
$organization = $organizations | Where-Object name -eq 'Summit Business Solutions'
$root = "$url/api/organizations/$($organization.id)/leadops"
$workflows = Invoke-RestMethod -Uri "$root/workflows" -WebSession $session
$target = $workflows | Where-Object name -eq $Workflow
if (-not $target -or @($target).Count -ne 1) { throw 'A unique Summit workflow with the requested name is required.' }
$csrf = Invoke-RestMethod -Uri "$url/api/auth/csrf" -WebSession $session -TimeoutSec 10
$headers = @{ 'X-CSRF-Token' = $csrf.token; 'Idempotency-Key' = $OperationKey }
if ($Async) { $headers.Prefer = 'respond-async' }
$body = @{ name = $Name; email = $Email } | ConvertTo-Json -Compress
Invoke-RestMethod -Uri "$root/workflows/$($target.id)/leads" -Method Post -WebSession $session -Headers $headers -ContentType 'application/json' -Body $body -TimeoutSec 30


