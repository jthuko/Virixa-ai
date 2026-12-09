[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$url = Get-UatApiUrl
if (-not (Test-UatHttp "$url/Health/n8n")) { throw 'The local n8n readiness probe failed.' }
$session = New-UatSession
$org = '88bb02fd-c9aa-4c5f-bec7-000000000001'
$root = "$url/api/organizations/$org/leadops"
$started = & (Join-Path $PSScriptRoot 'Submit-TestLead.ps1') -Name 'Synthetic private n8n inquiry' -Email "$([guid]::NewGuid().ToString('N'))@summit.example.test" -Workflow 'UAT / Private n8n orchestration'
$path = "$root/executions/$($started.executionId)"
$waiting = Invoke-RestMethod -Uri $path -WebSession $session -TimeoutSec 10
if ($waiting.execution.status -ne 'AwaitingApproval') { throw 'Private orchestration ran before approval.' }
$csrf = Invoke-RestMethod -Uri "$url/api/auth/csrf" -WebSession $session -TimeoutSec 10
$approval = @{
    Uri = "$root/approvals/$($waiting.approvals[0].id)/decision"; Method = 'Post'; WebSession = $session
    TimeoutSec = 10; Headers = @{ 'X-CSRF-Token' = $csrf.token }; ContentType = 'application/json'
    Body = '{"decision":"Approved","reason":"Synthetic private n8n acceptance"}'
}
Invoke-RestMethod @approval | Out-Null
$deadline = [DateTimeOffset]::UtcNow.AddSeconds(35)
do {
    $details = Invoke-RestMethod -Uri $path -WebSession $session -TimeoutSec 10
    if ($details.execution.status -in @('Succeeded','Failed','OrchestrationUncertain')) { break }
    Start-Sleep -Milliseconds 300
} while ([DateTimeOffset]::UtcNow -lt $deadline)
if ($details.execution.status -ne 'Succeeded' -or $details.usage.workflowUnits -ne 1) {
    throw "Private n8n execution ended as $($details.execution.status): $($details.execution.errorMessage)."
}

$execution = [guid]$started.executionId
$correlation = [guid]$details.execution.correlationId
$secret = [Text.Encoding]::UTF8.GetBytes((Get-UatIntakeSecret 'n8n-callback'))
$hmac = [Security.Cryptography.HMACSHA256]::new($secret)
try {
    $organization = [guid]$org
    $text = "$($organization.ToString('N')):$($execution.ToString('N')):$($correlation.ToString('N')):leadops-orchestrate:$($execution.ToString('N'))"
    $token = [BitConverter]::ToString($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($text))).Replace('-', '')
    $payload = @{
        organizationId = $org; executionId = $execution; correlationId = $correlation; eventId = $execution
        sentAt = [DateTimeOffset]::UtcNow.ToString('O'); status = 'Succeeded'
    }
    $callback = @{
        Uri = "$url/api/leadops/orchestration/callback"; Method = 'Post'; ContentType = 'application/json'
        Body = ($payload | ConvertTo-Json -Compress); Headers = @{ 'X-Virixa-Callback' = '0' * 64 }; TimeoutSec = 10
    }
    try { Invoke-RestMethod @callback | Out-Null; throw 'Unauthenticated callback was accepted.' }
    catch { if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 401) { throw } }
    $callback.Headers['X-Virixa-Callback'] = $token
    Invoke-RestMethod @callback | Out-Null
    $payload.sentAt = [DateTimeOffset]::UtcNow.AddMinutes(-10).ToString('O')
    $callback.Body = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod @callback | Out-Null; throw 'Stale callback was accepted.' }
    catch { if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 400) { throw } }
} finally {
    $hmac.Dispose()
    [Array]::Clear($secret,0,$secret.Length)
}
$query = "SET NOCOUNT ON; DECLARE @execution uniqueidentifier='$execution', @org uniqueidentifier='$org'; IF (SELECT COUNT(*) FROM dbo.WebhookEvents WHERE OrganizationId=@org AND CorrelationId='$correlation' AND Source='PrivateN8n') <> 1 THROW 51001,'Duplicate n8n receipt',1; IF (SELECT SUM(ConsumedWorkflowUnits) FROM dbo.UsageReservations WHERE OrganizationId=@org AND WorkflowExecutionId=@execution) <> 1 THROW 51002,'Duplicate workflow charge',1;"
& sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $query
if ($LASTEXITCODE -ne 0) { throw 'n8n SQL verification failed.' }
Write-Host 'n8n approval gating, authenticated dispatch and callback, replay rejection, durable correlation and one workflow charge passed.'

