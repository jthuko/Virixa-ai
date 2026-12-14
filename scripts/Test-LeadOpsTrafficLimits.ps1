[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$url = Get-UatApiUrl
$org = '88bb02fd-c9aa-4c5f-bec7-000000000001'
$root = "$url/api/organizations/$org"
$run = [guid]::NewGuid().ToString('N')

function Assert-ExpectedDenial([scriptblock]$Action, [int]$Status) {
    try { & $Action | Out-Null; throw "Expected HTTP $Status." }
    catch {
        if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne $Status) { throw }
        if (-not $_.Exception.Response.Headers['Retry-After']) { throw "HTTP $Status omitted Retry-After." }
    }
}

try {
    $env:LeadOps__WorkerEnabled = 'false'
    $env:LeadOps__GlobalIntakeQueueCapacity = '1'
    $env:LeadOps__OrganizationIntakeQueueCapacity = '1'
    $env:LeadOps__OrganizationIntakePerMinute = '2'
    & (Join-Path $PSScriptRoot 'Start-LeadOpsTestEnvironment.ps1') -RestartApi

    # Start with an empty rolling intake window. Avoid changing earlier fixture rows.
    $query = "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.WorkflowExecutions WHERE OrganizationId='$org' AND CreatedAt > DATEADD(minute,-1,SYSUTCDATETIME()) AND TriggerType IN ('manual','webhook','website-form');"
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds(65)
    do {
        $count = & sqlcmd -S localhost -E -C -I -b -W -h -1 -d VirixaAI_Validation -Q $query
        if ($LASTEXITCODE -ne 0) { throw 'Could not check the isolated traffic test window.' }
        if (($count -join '').Trim() -eq '0') { break }
        Start-Sleep -Seconds 2
    } while ([DateTimeOffset]::UtcNow -lt $deadline)
    if (($count -join '').Trim() -ne '0') { throw 'Traffic test requires an idle Summit intake window.' }

    $session = New-UatSession
    $submit = Join-Path $PSScriptRoot 'Submit-TestLead.ps1'
    $signed = Join-Path $PSScriptRoot 'Submit-SignedTestLead.ps1'
    $before = Invoke-RestMethod -Uri "$root/usage" -WebSession $session
    $work = & $submit -Name 'Traffic capacity fixture' -Email "$run-capacity@summit.example.test" -Async
    if ($work.status -ne 'Queued') { throw 'The first request was not queued.' }
    Assert-ExpectedDenial { & $signed -Name 'Queue overflow fixture' -Email "$run-overflow@summit.example.test" -EventId $run -Source website-form -Async } 503

    $csrf = Invoke-RestMethod -Uri "$url/api/auth/csrf" -WebSession $session
    Invoke-RestMethod -Uri "$root/leadops/executions/$($work.executionId)/cancel" -Method Post -WebSession $session -Headers @{ 'X-CSRF-Token' = $csrf.token } | Out-Null
    $cancelled = Invoke-RestMethod -Uri "$root/leadops/executions/$($work.executionId)" -WebSession $session
    if ($cancelled.execution.status -ne 'Cancelled' -or $cancelled.usage.workflowUnits -ne 0) { throw 'Queued cancellation did not release the hold.' }

    $retry = & $signed -Name 'Queue overflow fixture' -Email "$run-overflow@summit.example.test" -EventId $run -Source website-form
    $replay = & $signed -Name 'Queue overflow fixture' -Email "$run-overflow@summit.example.test" -EventId $run -Source website-form
    if (-not $retry.executionId -or -not $replay.duplicate -or $replay.executionId -ne $retry.executionId) {
        throw 'The signed website retry or replay did not preserve one durable execution.'
    }
    Assert-ExpectedDenial { & $submit -Name 'Rate overflow fixture' -Email "$run-rate-overflow@summit.example.test" } 429
    $after = Invoke-RestMethod -Uri "$root/usage" -WebSession $session
    if ($after.workflowsConsumed -ne $before.workflowsConsumed + 1 -or $after.workflowsReserved -ne $before.workflowsReserved) {
        throw 'Rejected or cancelled traffic left a charge or hold.'
    }
    Write-Host 'Queue capacity returned 503 with Retry-After, tenant intake limit returned 429, cancellation released the hold with zero charge, and a signed website submission retried and replayed safely.'
} finally {
    Remove-Item Env:LeadOps__WorkerEnabled,Env:LeadOps__GlobalIntakeQueueCapacity,Env:LeadOps__OrganizationIntakeQueueCapacity,Env:LeadOps__OrganizationIntakePerMinute -ErrorAction SilentlyContinue
    & (Join-Path $PSScriptRoot 'Start-LeadOpsTestEnvironment.ps1') -RestartApi
}

