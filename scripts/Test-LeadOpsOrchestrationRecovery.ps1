[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
Set-UatConfiguration
$url = Get-UatApiUrl
$org = [guid]'88bb02fd-c9aa-4c5f-bec7-000000000001'
$root = "$url/api/organizations/$org/leadops"
$state = $script:UatState
$api = $null
$stub = $null
if (Test-UatPort 5993) { throw 'Recovery fixture port 5993 is occupied.' }
$managed = Get-Content -Raw -LiteralPath (Join-Path $state 'backend.process.json') | ConvertFrom-Json
$previous = Get-Process -Id $managed.Id -ErrorAction Stop
if ($previous.StartTime.ToUniversalTime().Ticks.ToString() -ne $managed.StartTicks) { throw 'Managed API PID changed.' }

function Wait-Recovery($Action, [string]$Label, [int]$Seconds = 12) {
    $until = [datetimeoffset]::UtcNow.AddSeconds($Seconds)
    do {
        $value = & $Action
        if ($value) { return $value }
        Start-Sleep -Milliseconds 200
    } while ([datetimeoffset]::UtcNow -lt $until)
    throw "$Label timed out."
}

function Start-RecoveryApi([string]$Dispatch) {
    if ($script:api -and -not $script:api.HasExited) { Stop-Process -Id $script:api.Id; $script:api.WaitForExit() }
    $env:ASPNETCORE_URLS = $url
    $env:LeadOps__PrivateOrchestration__DispatchUrl = $Dispatch
    $script:api = Start-Process dotnet -ArgumentList ('"' + $script:UatAssembly + '"') -WorkingDirectory (Join-Path $script:UatRoot 'backend') -WindowStyle Hidden -PassThru
    Wait-Recovery { Test-UatHttp "$url/Health" } 'Recovery API' | Out-Null
}

function Request-Mutation($Session, [string]$Uri, [string]$Body) {
    $csrf = Invoke-RestMethod -Uri "$url/api/auth/csrf" -WebSession $Session -TimeoutSec 10
    $params = @{ Uri = $Uri; Method = 'Post'; WebSession = $Session; TimeoutSec = 10; Headers = @{ 'X-CSRF-Token' = $csrf.token } }
    if ($Body) { $params.ContentType = 'application/json'; $params.Body = $Body }
    Invoke-RestMethod @params | Out-Null
}

function New-RecoveryExecution($Session, [string]$Label) {
    $fixture = & (Join-Path $PSScriptRoot 'Submit-TestLead.ps1') -Name "Phase 7 $Label" -Email "$([guid]::NewGuid().ToString('N'))@summit.example.test" -Workflow 'UAT / Private n8n orchestration'
    $entry = Invoke-RestMethod -Uri "$root/executions/$($fixture.executionId)" -WebSession $Session -TimeoutSec 10
    Request-Mutation $Session "$root/approvals/$($entry.approvals[0].id)/decision" '{"decision":"Approved","reason":"Synthetic recovery test"}'
    return $entry.execution
}

function Wait-Execution($Session, $Execution, [string]$Status, [int]$Seconds = 12) {
    Wait-Recovery {
        $current = Invoke-RestMethod -Uri "$root/executions/$($Execution.id)" -WebSession $Session -TimeoutSec 10
        if ($current.execution.status -eq $Status) { $current }
    } $Status $Seconds
}

function Send-Callback($Execution, [guid]$Event, [int]$Status, [guid]$Tenant = $org) {
    $id = [guid]$Execution.id
    $correlation = [guid]$Execution.correlationId
    $text = "$($Tenant.ToString('N')):$($id.ToString('N')):$($correlation.ToString('N')):leadops-orchestrate:$($id.ToString('N'))"
    $key = [Text.Encoding]::UTF8.GetBytes((Get-UatIntakeSecret 'n8n-callback'))
    $hmac = [Security.Cryptography.HMACSHA256]::new($key)
    try {
        $token = [BitConverter]::ToString($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($text))).Replace('-', '')
        $body = @{ organizationId = $Tenant; executionId = $id; correlationId = $correlation; eventId = $Event; sentAt = [DateTimeOffset]::UtcNow.ToString('O'); status = 'Succeeded' }
        try {
            $result = Invoke-WebRequest -UseBasicParsing -Uri "$url/api/leadops/orchestration/callback" -Method Post -ContentType 'application/json' -Headers @{ 'X-Virixa-Callback' = $token } -Body ($body | ConvertTo-Json -Compress) -TimeoutSec 10
            if ($result.StatusCode -ne $Status) { throw "Callback returned $($result.StatusCode), expected $Status." }
        } catch {
            if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne $Status) { throw }
        }
    } finally {
        $hmac.Dispose()
        [Array]::Clear($key, 0, $key.Length)
    }
}

Stop-Process -Id $previous.Id
$previous.WaitForExit()
try {
    Start-RecoveryApi 'http://127.0.0.1:5993/unavailable'
    $owner = New-UatSession
    $outage = New-RecoveryExecution $owner 'dispatch outage'
    $unknown = Wait-Execution $owner $outage 'OrchestrationUncertain'
    if ($unknown.execution.errorMessage -ne 'DispatchOutcomeUnknown') { throw 'Dispatch outage was not retained as uncertain.' }

    $stubPath = Join-Path $script:UatRoot 'tests\LeadOps.Recovery\provider.mjs'
    $stub = Start-Process node -ArgumentList ('"' + $stubPath + '"') -WindowStyle Hidden -PassThru
    Wait-Recovery { Test-UatHttp 'http://127.0.0.1:5993/healthz' } 'Synthetic provider' | Out-Null
    Start-RecoveryApi 'http://127.0.0.1:5993/accepted'
    $owner = New-UatSession
    $eventId = [guid]::NewGuid()
    Send-Callback $outage $eventId 404 ([guid]'88bb02fd-c9aa-4c5f-bec7-000000000003')
    Send-Callback $outage $eventId 204
    Send-Callback $outage $eventId 204
    Send-Callback $outage ([guid]::NewGuid()) 409
    if ((Wait-Execution $owner $outage 'Succeeded').usage.workflowUnits -ne 1) { throw 'Recovery changed workflow charges.' }

    $timeout = New-RecoveryExecution $owner 'callback timeout'
    Wait-Execution $owner $timeout 'AwaitingOrchestrationCallback' | Out-Null
    $result = Wait-Execution $owner $timeout 'OrchestrationUncertain' 45
    if ($result.execution.errorMessage -ne 'CallbackOrDispatchTimeout') { throw 'Callback deadline was not recorded.' }
    Send-Callback $timeout ([guid]::NewGuid()) 204
    Wait-Execution $owner $timeout 'Succeeded' | Out-Null

    $env:LeadOps__PrivateOrchestration__RetryBaseSeconds = '12'
    Start-RecoveryApi 'http://127.0.0.1:5993/busy'
    $owner = New-UatSession
    $busy = New-RecoveryExecution $owner 'dispatch retry cancellation'
    $key = 'leadops-orchestrate:' + ([guid]$busy.id).ToString('N')
    Wait-Recovery {
        $result = & sqlcmd -S localhost -E -C -I -b -W -h -1 -d VirixaAI_Validation -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.OutboxMessages WHERE OrganizationId='$org' AND OperationKey='$key' AND Attempts>0 AND AvailableAt>SYSUTCDATETIME() AND LeaseOwnerId IS NULL AND DispatchedAt IS NULL;"
        if ($LASTEXITCODE -ne 0) { throw 'Could not verify retry scheduling.' }
        ($result -join '').Trim() -eq '1'
    } 'Dispatch retry' | Out-Null
    Send-Callback $busy ([guid]::NewGuid()) 409
    Request-Mutation $owner "$root/executions/$($busy.id)/cancel" ''
    Send-Callback $busy ([guid]::NewGuid()) 409
    if ((Wait-Execution $owner $busy 'Cancelled').usage.workflowUnits -ne 1) { throw 'Cancellation changed settled usage.' }
    Write-Host 'Dispatch outage, recovery on restart, callback timeout, replay, cross-tenant denial, scheduled retry and cancellation passed.'
} finally {
    foreach ($process in @($api,$stub)) {
        if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id; $process.WaitForExit() }
    }
    Remove-Item Env:LeadOps__PrivateOrchestration__RetryBaseSeconds -ErrorAction SilentlyContinue
    & (Join-Path $PSScriptRoot 'Start-LeadOpsTestEnvironment.ps1')
}

