param(
    [string]$ApiAssembly,
    [switch]$WorkerReliability,
    [ValidateRange(1, 10000)][int]$PlatformDailyWorkflowLimit = 100
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$ApiAssembly) { $ApiAssembly = Join-Path $root 'backend/bin/Release/net9.0/Virixa.Api.dll' }
$ApiAssembly = (Resolve-Path -LiteralPath $ApiAssembly).Path
$origin = 'http://127.0.0.1:5198'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = $origin
$env:LeadOps__EnableValidationEntitlements = "true"
$env:Usage__PlatformDailyWorkflowLimit = "$PlatformDailyWorkflowLimit"
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=VirixaAI_Validation;Integrated Security=True;TrustServerCertificate=True'
$run = [guid]::NewGuid().ToString('N')
$password = [guid]::NewGuid().ToString('N') + '!aA2'
$owner = @{ email = "virixa-check-$run-owner@example.test"; password = $password }
$outsider = @{ email = "virixa-check-$run-outsider@example.test"; password = $password }
$ownerSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$outsiderSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$anonymous = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$organizationId = $null

function Call-Api($Session, $Method, $Path, $Expected, $Data = $null, [switch]$Csrf, [string]$OperationKey) {
    [void]$Session.Headers.Remove("X-CSRF-Token")
    $parameters = @{ Method = $Method; Uri = "$origin$Path"; WebSession = $Session; UseBasicParsing = $true; TimeoutSec = 30 }
    if ($null -ne $Data) {
        $parameters.ContentType = 'application/json'
        $parameters.Body = ConvertTo-Json $Data -Compress
    }
    if ($Csrf) {
        $token = (Call-Api $Session Get '/api/auth/csrf' 200 | ConvertFrom-Json).token
        $parameters.Headers = @{ 'X-CSRF-Token' = $token }
    }
    try {
        if ($OperationKey) { $parameters.Headers["Idempotency-Key"] = $OperationKey }
        $response = Invoke-WebRequest @parameters
        if ([int]$response.StatusCode -ne $Expected) {
            throw "$Method $Path expected $Expected, got $($response.StatusCode)"
        }
        $response.Content
    } catch {
        $actual = [int]$_.Exception.Response.StatusCode
        if ($actual -eq 0) { throw "$Method $Path failed: $($_.Exception.Message)" }
        if ($actual -ne $Expected) { throw "$Method $Path expected $Expected, got $actual" }
    }
}

$env:LeadOps__WorkerEnabled = 'false'
$api = Start-Process dotnet -ArgumentList ('"' + $ApiAssembly + '"') -WorkingDirectory $root -WindowStyle Hidden -PassThru
try {
    $healthy = $false
    foreach ($attempt in 1..20) {
        try { Call-Api $anonymous Get '/Health' 200 | Out-Null; $healthy = $true; break }
        catch { if ($api.HasExited) { throw }; Start-Sleep -Milliseconds 400 }
    }
    if (!$healthy) { throw 'API did not start' }
    Call-Api $anonymous Get '/api/auth/me' 401
    Call-Api $anonymous Get '/api/organizations' 401
    Call-Api $ownerSession Post '/api/auth/register' 400 $owner
    Call-Api $ownerSession Post '/api/auth/register' 400 @{ email = $owner.email; password = 'weak' } -Csrf
    Call-Api $ownerSession Post '/api/auth/register' 201 $owner -Csrf
    Call-Api $outsiderSession Post '/api/auth/register' 201 $outsider -Csrf
    Call-Api $ownerSession Post '/api/auth/login' 204 $owner -Csrf
    Call-Api $outsiderSession Post '/api/auth/login' 204 $outsider -Csrf
    $current = Call-Api $outsiderSession Get '/api/auth/me' 200 | ConvertFrom-Json
    $organization = Call-Api $ownerSession Post '/api/organizations' 201 @{ name = "Validation $run" } -Csrf | ConvertFrom-Json
    $organizationId = [guid]$organization.id
    $path = "/api/organizations/$organizationId"
    Call-Api $ownerSession Get $path 200 | Out-Null
    Call-Api $outsiderSession Get $path 404
    Call-Api $outsiderSession Get "$path/usage" 404
    $usage = Call-Api $ownerSession Get "$path/usage" 200 | ConvertFrom-Json
    if ($usage.hasPaidEntitlement -or $usage.workflowAllowance -ne 0 -or $usage.aiCreditAllowance -ne 0) {
        throw 'An organization without verified payment received paid allowances'
    }
    Call-Api $outsiderSession Get "$path/members" 404
    Call-Api $outsiderSession Put "$path/members/$($current.id)" 404 @{ role = 'Administrator' } -Csrf
    Call-Api $outsiderSession Delete "$path/members/$($current.id)" 404 -Csrf
    Call-Api $outsiderSession Put "$path/members" 404 @{ email = $outsider.email; role = 'Member' } -Csrf
    Call-Api $ownerSession Put "$path/members" 404 @{ email = "missing-$run@example.test"; role = 'Member' } -Csrf
    Call-Api $ownerSession Put "$path/members" 204 @{ email = $outsider.email.ToUpperInvariant(); role = 'Member' } -Csrf
    $memberRows = Call-Api $ownerSession Get "$path/members" 200 | ConvertFrom-Json
    if (!($memberRows | Where-Object { $_.accountId -eq $current.id -and $_.email -eq $outsider.email -and $_.role -eq 'Member' })) {
        throw 'Email-based membership was not visible in the tenant member list'
    }
    Call-Api $outsiderSession Put "$path/members" 403 @{ email = $outsider.email; role = 'Administrator' } -Csrf
    Call-Api $outsiderSession Get $path 200 | Out-Null
    Call-Api $outsiderSession Get "$path/members" 403
    Call-Api $outsiderSession Put "$path/members/$($current.id)" 403 @{ role = 'Administrator' } -Csrf
    Call-Api $ownerSession Delete "$path/members/$($current.id)" 204 -Csrf
    Call-Api $outsiderSession Get $path 404

    $unpaidIntake = "$path/leadops/workflows/$([guid]::NewGuid())/leads"
    Call-Api $ownerSession Post $unpaidIntake 402 @{ name = 'Unpaid'; email = 'unpaid@example.test' } -Csrf -OperationKey "unpaid-$run"
    Call-Api $outsiderSession Post $unpaidIntake 404 @{ name = 'Other'; email = 'other@example.test' } -Csrf -OperationKey "other-$run"

    $sql = @"
SET XACT_ABORT ON;
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected database', 1;
BEGIN TRANSACTION;
DECLARE @organization uniqueidentifier = '$organizationId', @plan uniqueidentifier = NEWID(),
        @subscription uniqueidentifier = NEWID(), @now datetimeoffset = SYSUTCDATETIME();
DECLARE @start datetimeoffset = DATEADD(minute, -1, @now), @finish datetimeoffset = DATEADD(hour, 1, @now);
INSERT dbo.AutomationPlans (Id, Name, MonthlyPrice, Currency, MonthlyWorkflowExecutions, MonthlyAiCredits, MaxActiveWorkflows, MaxIntegrations, MaxTeamMembers, IsActive, CreatedAt)
VALUES (@plan, 'Validation $run', 1, 'USD', 1, 0, 1, 0, 2, 1, @now);
INSERT dbo.OrganizationSubscriptions (Id, OrganizationId, AutomationPlanId, Status, CurrentPeriodStart, CurrentPeriodEnd, StripeSubscriptionId, UpdatedAt, CreatedAt)
VALUES (@subscription, @organization, @plan, 'Active', @start, @finish, 'virixa_fixture_$run', @now, @now);
INSERT dbo.BillingPeriods (Id, OrganizationId, OrganizationSubscriptionId, StartsAt, EndsAt, CreatedAt)
VALUES (NEWID(), @organization, @subscription, @start, @finish, @now);
INSERT dbo.OrganizationPayments (Id, OrganizationId, OrganizationSubscriptionId, Amount, Currency, Status, StripePaymentId, CreatedAt)
VALUES (NEWID(), @organization, @subscription, 1, 'USD', 'Succeeded', 'virixa_fixture_$run', @now);
COMMIT;
"@
    sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $sql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Validation entitlement fixture setup failed' }

    $ownerAccount = Call-Api $ownerSession Get '/api/auth/me' 200 | ConvertFrom-Json
    $rules = @{
        name = 'Validation workflow'; qualificationThreshold = 10
        qualification = @(@{ field = 'emailDomain'; operator = 'equals'; value = 'example.test'; points = 20; priority = 1 })
        assignments = @(@{ accountId = $ownerAccount.id; minimumScore = 10; priority = 1 })
    }
    $workflow = Call-Api $ownerSession Post "$path/leadops/workflows" 200 $rules -Csrf | ConvertFrom-Json
    $intake = "$path/leadops/workflows/$($workflow.id)/leads"

    Add-Type -AssemblyName System.Net.Http
    $token = (Call-Api $ownerSession Get '/api/auth/csrf' 200 | ConvertFrom-Json).token
    $race = @(
        @{ name = '  Validation Lead  '; email = 'FIRST@EXAMPLE.TEST' },
        @{ name = 'Second Lead'; email = 'SECOND@EXAMPLE.TEST' }
    )
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.CookieContainer = $ownerSession.Cookies
    $client = [System.Net.Http.HttpClient]::new($handler)
    $requests = @()
    $tasks = @()
    try {
        for ($i = 0; $i -lt $race.Length; $i++) {
            $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post, "$origin$intake")
            $request.Headers.Add('X-CSRF-Token', $token)
            $request.Headers.Add('Idempotency-Key', "$run-race-$i")
            $request.Content = [System.Net.Http.StringContent]::new(
                ($race[$i] | ConvertTo-Json -Compress), [System.Text.Encoding]::UTF8, 'application/json')
            $requests += $request
            $tasks += $client.SendAsync($request)
        }

        $winner = -1
        $denied = 0
        for ($i = 0; $i -lt $tasks.Length; $i++) {
            $response = $tasks[$i].GetAwaiter().GetResult()
            try {
                switch ([int]$response.StatusCode) {
                    200 {
                        if ($winner -ne -1) { throw 'Concurrent requests both consumed the last allowance' }
                        $winner = $i
                        $receipt = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
                    }
                    409 { $denied++ }
                    default { throw "Concurrent intake returned HTTP $([int]$response.StatusCode)" }
                }
            } finally {
                $response.Dispose()
            }
        }
        if ($winner -eq -1 -or $denied -ne 1) { throw 'Exactly one concurrent request must be admitted' }
        $leadInput = $race[$winner]
        $admittedKey = "$run-race-$winner"
    } finally {
        foreach ($request in $requests) { $request.Dispose() }
        $client.Dispose()
    }
    if ($receipt.duplicate -or !$receipt.executionId) { throw 'First intake did not produce an execution' }
    $contactDuplicate = Call-Api $ownerSession Post $intake 200 $leadInput -Csrf -OperationKey "$run-contact" | ConvertFrom-Json
    if (!$contactDuplicate.duplicate -or $contactDuplicate.leadId -ne $receipt.leadId) { throw 'Contact deduplication failed' }
    Call-Api $ownerSession Post $intake 409 @{ name = 'Different lead'; email = 'other@example.test' } -Csrf -OperationKey "$run-contact"
    Call-Api $anonymous Post "$path/leadops/workflows/$($workflow.id)/intake/webhook" 401 $leadInput
    $replay = Call-Api $ownerSession Post $intake 200 $leadInput -Csrf -OperationKey $admittedKey | ConvertFrom-Json
    if (!$replay.duplicate -or $replay.executionId -ne $receipt.executionId) { throw 'Replay did not return the original execution' }
    Call-Api $ownerSession Post $intake 409 @{ name = 'Different lead'; email = 'other@example.test' } -Csrf -OperationKey $admittedKey
    Call-Api $ownerSession Post $intake 409 @{ name = 'Different lead'; email = 'other@example.test' } -Csrf -OperationKey "$run-2"
    Call-Api $outsiderSession Get "$path/leadops/leads/$($receipt.leadId)" 404
    $details = Call-Api $ownerSession Get "$path/leadops/leads/$($receipt.leadId)" 200 | ConvertFrom-Json
    if ($details.lead.status -ne 'Assigned' -or $details.lead.email -ne $leadInput.email.ToLowerInvariant() -or
        $details.lead.qualificationScore -ne 20 -or $details.lead.assignedToUserId -ne $ownerAccount.id -or
        $details.activities[0].workflowExecutionId -ne $receipt.executionId) { throw 'Lead qualification, normalization, or assignment failed' }
    $usage = Call-Api $ownerSession Get "$path/usage" 200 | ConvertFrom-Json
    if (!$usage.hasPaidEntitlement -or $usage.workflowsConsumed -ne 1) { throw 'Usage should be exactly one execution' }
    $expirySql = @"
SET XACT_ABORT ON;
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1;
BEGIN TRANSACTION;
DECLARE @ended datetimeoffset = DATEADD(second, -5, SYSUTCDATETIME());
UPDATE period SET EndsAt = @ended
FROM dbo.BillingPeriods AS period
JOIN dbo.OrganizationSubscriptions AS sub
  ON sub.Id = period.OrganizationSubscriptionId AND sub.OrganizationId = period.OrganizationId
WHERE period.OrganizationId = '$organizationId' AND sub.StripeSubscriptionId = 'virixa_fixture_$run';
UPDATE dbo.OrganizationSubscriptions SET CurrentPeriodEnd = @ended
WHERE OrganizationId = '$organizationId' AND StripeSubscriptionId = 'virixa_fixture_$run';
COMMIT;
"@
    sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $expirySql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not expire fixture' }
    Call-Api $ownerSession Post $intake 402 @{ name = 'Expired'; email = 'expired@example.test' } -Csrf -OperationKey "expired-$run"
    $assertSql = @"
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1;
DECLARE @org uniqueidentifier = '$organizationId';
IF (SELECT COUNT(*) FROM dbo.WorkflowExecutions WHERE OrganizationId = @org) <> 1
    THROW 51001, 'Rejected or repeated request created an execution', 1;
IF (SELECT COUNT(*) FROM dbo.UsageReservations WHERE OrganizationId = @org) <> 1 OR NOT EXISTS
    (SELECT 1 FROM dbo.UsageReservations WHERE OrganizationId = @org AND Status = 'Settled' AND ConsumedWorkflowUnits = 1)
    THROW 51002, 'Incorrect reservation or charge count', 1;
IF EXISTS (SELECT 1 FROM dbo.AiUsageLogs WHERE OrganizationId = @org)
    OR EXISTS (SELECT 1 FROM dbo.OutboxMessages WHERE OrganizationId = @org)
    THROW 51003, 'Unexpected AI usage or outbound work', 1;
IF (SELECT COUNT(*) FROM dbo.AuditLogs WHERE OrganizationId = @org
    AND Action IN ('LeadOpsIntakeDeniedNoEntitlement', 'LeadOpsIntakeDeniedNoAllowance')) < 3
    THROW 51004, 'Missing denial audit events', 1;
"@
    sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $assertSql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Admission accounting and side-effect assertions failed' }
    'Deterministic LeadOps and SQL-backed entitlement, allowance contention, and idempotency checks passed.'


    $enableSql = "IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1; BEGIN TRANSACTION; DECLARE @future datetimeoffset = DATEADD(hour, 1, SYSUTCDATETIME()); UPDATE dbo.BillingPeriods SET EndsAt = @future WHERE OrganizationId = '$organizationId'; UPDATE dbo.OrganizationSubscriptions SET CurrentPeriodEnd = @future WHERE OrganizationId = '$organizationId' AND StripeSubscriptionId = 'virixa_fixture_$run'; UPDATE dbo.AutomationPlans SET MonthlyWorkflowExecutions = 3 WHERE Name = 'Validation $run'; COMMIT;"
    sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $enableSql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not prepare signed intake fixture' }

    $key = New-Object byte[] 32
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($key) } finally { $rng.Dispose() }
    $organizationKey = ([guid]$organizationId).ToString('N')
    $workflowKey = ([guid]$workflow.id).ToString('N')
    $base64Key = [Convert]::ToBase64String($key)
    $settings = @("LeadOps__IntakeKeys__${organizationKey}__${workflowKey}__webhook", "LeadOps__IntakeKeys__${organizationKey}__${workflowKey}__website-form")
    foreach ($setting in $settings) { [Environment]::SetEnvironmentVariable($setting, $base64Key) }
    $priorOrigin = $origin
    $origin = 'http://127.0.0.1:5199'
    $env:ASPNETCORE_URLS = $origin
    try {
        $signedApi = Start-Process dotnet -ArgumentList ('"' + $ApiAssembly + '"') -WorkingDirectory $root -WindowStyle Hidden -PassThru
        $ready = $false
        foreach ($attempt in 1..20) {
            try { Call-Api $anonymous Get '/Health' 200 | Out-Null; $ready = $true; break }
            catch { if ($signedApi.HasExited) { throw }; Start-Sleep -Milliseconds 400 }
        }
        if (!$ready) { throw 'Signed intake API did not start' }

        function Send-SignedLead($Source, $EventId, $InputData, $Expected, [switch]$WrongScope, [switch]$Expired, [switch]$MissingSignature, [switch]$Malformed, [switch]$BuildRequest) {
            $json = if ($Malformed) { '{"name":' } else { $InputData | ConvertTo-Json -Compress }; $bytes = [Text.Encoding]::UTF8.GetBytes($json)
            $sha = [Security.Cryptography.SHA256]::Create()
            try { $digest = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '') }
            finally { $sha.Dispose() }
            $timestamp = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
            if ($Expired) { $timestamp -= 600 }
            $signedWorkflow = if ($WrongScope) { [guid]::NewGuid().ToString('N') } else { $workflowKey }
            $canonical = @($organizationKey, $signedWorkflow, $Source, $timestamp, $EventId, $digest) -join [char]10
            $hmac = [Security.Cryptography.HMACSHA256]::new($key)
            try { $signature = [BitConverter]::ToString($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($canonical))).Replace('-', '') }
            finally { $hmac.Dispose() }
            $headers = @{ 'X-Virixa-Event' = $EventId; 'X-Virixa-Timestamp' = [string]$timestamp; 'X-Virixa-Signature' = $signature }
            if ($BuildRequest) {
                $request = [System.Net.Http.HttpRequestMessage]::new(
                    [System.Net.Http.HttpMethod]::Post, "$origin$path/leadops/workflows/$($workflow.id)/intake/$Source")
                foreach ($header in $headers.GetEnumerator()) { $request.Headers.Add($header.Key, $header.Value) }
                $request.Content = [System.Net.Http.ByteArrayContent]::new($bytes)
                $request.Content.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::new('application/json')
                return $request
            }
            if ($MissingSignature) { $headers.Remove('X-Virixa-Signature') }
            $parameters = @{
                Uri = "$origin$path/leadops/workflows/$($workflow.id)/intake/$Source"; Headers = $headers; Body = $bytes
                Method = 'Post'; ContentType = 'application/json'; UseBasicParsing = $true; TimeoutSec = 30
            }
            try {
                $result = Invoke-WebRequest @parameters
                if ([int]$result.StatusCode -ne $Expected) { throw "Unexpected signed intake status $($result.StatusCode)" }
                $result.Content | ConvertFrom-Json
            } catch {
                $actual = [int]$_.Exception.Response.StatusCode
                if ($actual -eq 0) { throw }
                if ($actual -ne $Expected) { throw "Expected signed intake status $Expected, got $actual" }
            }
        }

        $signedLead = @{ name = 'Signed Lead'; email = 'signed@example.test' }
        Send-SignedLead webhook "$run-invalid" $signedLead 401 -WrongScope
        Send-SignedLead webhook "$run-expired" $signedLead 401 -Expired
        Send-SignedLead webhook "$run-missing" $signedLead 401 -MissingSignature
        Send-SignedLead website-form "$run-malformed" $signedLead 400 -Malformed
        # Make the fixture qualification step unavailable after admission has saved its hold.
        $stepFixtureSql = "IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1; UPDATE step SET StepType = '{1}' FROM dbo.WorkflowSteps AS step JOIN dbo.WorkflowVersions AS version ON version.OrganizationId = step.OrganizationId AND version.Id = step.WorkflowVersionId WHERE step.OrganizationId = '$organizationId' AND version.WorkflowId = '$($workflow.id)' AND step.StepType = '{0}'; IF @@ROWCOUNT <> 1 THROW 51001, 'Expected exactly one fixture qualification step', 1;"
        sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q ($stepFixtureSql -f 'Qualify', 'ValidationFault') | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Could not configure signed intake rollback fixture' }
        try {
            Send-SignedLead webhook "$run-webhook" $signedLead 500
        } finally {
            sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q ($stepFixtureSql -f 'ValidationFault', 'Qualify') | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'Could not restore the fixture qualification step' }
        }

        $signedClient = [System.Net.Http.HttpClient]::new()
        $signedClient.Timeout = [TimeSpan]::FromSeconds(30)
        $signedRequests = @(1..2 | ForEach-Object {
            Send-SignedLead webhook "$run-webhook" $signedLead 200 -BuildRequest
        })
        try {
            $signedTasks = @($signedRequests | ForEach-Object { $signedClient.SendAsync($_) })
            $signedResults = @($signedTasks | ForEach-Object {
                $signedResponse = $_.GetAwaiter().GetResult()
                try {
                    if ([int]$signedResponse.StatusCode -ne 200) {
                        throw "Concurrent signed intake returned HTTP $([int]$signedResponse.StatusCode)"
                    }
                    $signedResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
                } finally { $signedResponse.Dispose() }
            })
            $signed = @($signedResults | Where-Object { !$_.duplicate })
            if ($signed.Count -ne 1 -or @($signedResults | Where-Object { $_.executionId -ne $signed[0].executionId }).Count) {
                throw 'Concurrent signed deliveries did not converge on one execution'
            }
            $signed = $signed[0]
        } finally {
            foreach ($signedRequest in $signedRequests) { $signedRequest.Dispose() }
            $signedClient.Dispose()
        }
        $signedReplay = Send-SignedLead webhook "$run-webhook" $signedLead 200
        if ($signed.duplicate -or !$signedReplay.duplicate -or $signed.executionId -ne $signedReplay.executionId) {
            throw 'Webhook replay did not return the original execution'
        }
        Send-SignedLead webhook "$run-webhook" @{ name = 'Changed payload'; email = 'different@example.test' } 409
        $duplicateContact = Send-SignedLead website-form "$run-contact" @{ name = 'Same contact'; email = 'SIGNED@example.test' } 200
        if (!$duplicateContact.duplicate -or $duplicateContact.leadId -ne $signed.leadId -or $duplicateContact.executionId) {
            throw 'Signed contact deduplication did not return the original lead'
        }
        $form = Send-SignedLead website-form "$run-form" @{ name = 'Website Lead'; email = 'web@example.test' } 200
        if ($form.duplicate -or !$form.executionId) { throw 'Website intake did not create an execution' }
        Send-SignedLead webhook "$run-over" @{ name = 'Over allowance'; email = 'over@example.test' } 409
        foreach ($signedReceipt in @($signed, $form)) {
            $signedDetails = Call-Api $ownerSession Get "$path/leadops/leads/$($signedReceipt.leadId)" 200 | ConvertFrom-Json
            if ($signedDetails.lead.status -ne 'Assigned' -or $signedDetails.lead.qualificationScore -ne 20 -or
                $signedDetails.lead.assignedToUserId -ne $ownerAccount.id) {
                throw 'Signed lead did not follow the published qualification and assignment rules'
            }
            Call-Api $outsiderSession Get "$path/leadops/leads/$($signedReceipt.leadId)" 404
        }
        $signedSql = @"
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1;
DECLARE @org uniqueidentifier = '$organizationId';
IF (SELECT COUNT(*) FROM dbo.Leads WHERE OrganizationId = @org) <> 3
    THROW 51001, 'Signed intake produced an incorrect lead count', 1;
IF (SELECT COUNT(*) FROM dbo.WorkflowExecutions WHERE OrganizationId = @org AND TriggerType IN ('webhook', 'website-form')) <> 2
    THROW 51002, 'Signed intake produced an incorrect execution count', 1;
IF (SELECT COUNT(*) FROM dbo.UsageReservations WHERE OrganizationId = @org AND Status = 'Settled' AND ConsumedWorkflowUnits = 1) <> 3
    OR (SELECT COUNT(*) FROM dbo.UsageReservations WHERE OrganizationId = @org) <> 3
    THROW 51003, 'Signed intake produced an incorrect charge count', 1;
IF (SELECT COUNT(DISTINCT Activity.WorkflowExecutionId)
    FROM dbo.LeadActivities AS Activity JOIN dbo.WorkflowExecutions AS Execution
    ON Execution.OrganizationId = Activity.OrganizationId AND Execution.Id = Activity.WorkflowExecutionId
    WHERE Execution.OrganizationId = @org AND Execution.TriggerType IN ('webhook', 'website-form')) <> 2
    THROW 51004, 'Signed intake did not persist lead activities', 1;
IF (SELECT COUNT(*) FROM dbo.AuditLogs
    WHERE OrganizationId = @org AND Action = 'LeadOpsIntakeCompleted'
    AND EntityId IN ('$($signed.executionId)', '$($form.executionId)')) <> 2
    THROW 51005, 'Signed intake did not persist audit receipts', 1;
"@
        sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $signedSql | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Signed intake accounting or persistence assertions failed' }
        sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $expirySql | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Could not expire signed intake fixture' }
        try {
            Send-SignedLead website-form "$run-unpaid" @{ name = 'Unpaid'; email = 'signed-unpaid@example.test' } 402
        } finally {
            sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $enableSql | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'Could not restore validation fixture entitlement' }
        }
        'Signed intake signature, input, scope, concurrent replay, deduplication, entitlement, allowance, audit, and settlement checks passed.'
    } finally {
        if ($signedApi -and !$signedApi.HasExited) { Stop-Process -Id $signedApi.Id }
        foreach ($setting in $settings) { [Environment]::SetEnvironmentVariable($setting, $null) }
        [Array]::Clear($key, 0, $key.Length)
        $origin = $priorOrigin
        $env:ASPNETCORE_URLS = $origin
    }


    if ($WorkerReliability) {
        $env:LeadOps__RetryBaseSeconds = '3'
        $env:LeadOps__WorkerMaxAttempts = '3'
    }
    $approvalFixtureSql = "IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1; UPDATE dbo.AutomationPlans SET MonthlyWorkflowExecutions = 7 WHERE Name = 'Validation $run';"
    sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $approvalFixtureSql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not prepare approval fixture' }
    $rules.workflowId = $workflow.id
    $rules.requiresApproval = $true
    $rules.approvalAccountId = $ownerAccount.id
    Call-Api $ownerSession Post "$path/leadops/workflows" 200 $rules -Csrf | Out-Null
    foreach ($expected in @('Rejected', 'Approved', 'Cancelled', 'Expired')) {
        $pending = Call-Api $ownerSession Post $intake 200 @{ name = "$expected fixture"; email = "$expected@example.test" } -Csrf -OperationKey "$run-approval-$expected" | ConvertFrom-Json
        $executionPath = "$path/leadops/executions/$($pending.executionId)"
        $waiting = Call-Api $ownerSession Get $executionPath 200 | ConvertFrom-Json
        if ($waiting.execution.status -ne 'AwaitingApproval' -or $waiting.approvals[0].status -ne 'Pending') {
            throw 'Protected finalization did not wait for approval'
        }
        $approvalId = $waiting.approvals[0].id
        $decisionPath = "$path/leadops/approvals/$approvalId/decision"
        Call-Api $outsiderSession Post $decisionPath 404 @{ decision = 'Approved'; reason = 'Outsider' } -Csrf
        if ($expected -eq 'Cancelled') {
            Call-Api $ownerSession Post "$executionPath/cancel" 204 -Csrf
        } elseif ($expected -eq 'Expired') {
            $expireApprovalSql = "IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1; UPDATE dbo.ApprovalRequests SET RequestedAt = DATEADD(day, -2, SYSUTCDATETIME()) WHERE Id = '$approvalId' AND OrganizationId = '$organizationId';"
            sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $expireApprovalSql | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'Could not expire approval fixture' }
            Call-Api $ownerSession Post $decisionPath 409 @{ decision = 'Approved'; reason = 'Too late' } -Csrf
        } else {
            $decision = @{ decision = $expected; reason = "Validation $expected" }
            Call-Api $ownerSession Post $decisionPath 204 $decision -Csrf
            Call-Api $ownerSession Post $decisionPath 204 $decision -Csrf
            Call-Api $ownerSession Post $decisionPath 409 @{ decision = $expected; reason = 'Different request' } -Csrf
        }
        if ($expected -eq 'Approved') {
            $queued = Call-Api $ownerSession Get $executionPath 200 | ConvertFrom-Json
            if ($queued.execution.status -ne 'Queued') { throw 'Approval did not persist a queued execution' }
            Stop-Process -Id $api.Id
            $api.WaitForExit()
            $env:LeadOps__WorkerEnabled = 'true'
            $api = Start-Process dotnet -ArgumentList ('"' + $ApiAssembly + '"') -WorkingDirectory $root -WindowStyle Hidden -PassThru
            $healthy = $false
            foreach ($attempt in 1..20) {
                try { Call-Api $anonymous Get '/Health' 200 | Out-Null; $healthy = $true; break }
                catch { if ($api.HasExited) { throw }; Start-Sleep -Milliseconds 400 }
            }
            if (!$healthy) { throw 'Restarted approval worker API did not start' }
        }
        foreach ($attempt in 1..40) {
            $final = Call-Api $ownerSession Get $executionPath 200 | ConvertFrom-Json
            if ($final.execution.status -notin @('Queued', 'RetryScheduled')) { break }
            Start-Sleep -Milliseconds 250
        }
        $lead = Call-Api $ownerSession Get "$path/leadops/leads/$($pending.leadId)" 200 | ConvertFrom-Json
        $finalStatus = if ($expected -eq 'Approved') { 'Succeeded' } else { $expected }
        $leadStatus = if ($expected -eq 'Approved') { 'Assigned' } else { $expected }
        if ($final.execution.status -ne $finalStatus -or $final.approvals[0].status -ne $expected -or $lead.lead.status -ne $leadStatus) {
            throw "Expected $expected, got execution $($final.execution.status), approval $($final.approvals[0].status), lead $($lead.lead.status)"
        }
    }
    $approvalHistory = Call-Api $ownerSession Get "$path/leadops/approvals" 200 | ConvertFrom-Json
    if ($approvalHistory.Count -ne 4) { throw 'Approval history did not include all four cases' }
    'Human approval, rejection, cancellation, expiry, repeated decisions, and cross-tenant authorization checks passed.'

    if ($WorkerReliability) { . (Join-Path $root 'scripts/Test-LeadOpsApprovalWorker.ps1') }

    Call-Api $outsiderSession Post '/api/auth/logout' 400
    Call-Api $outsiderSession Post '/api/auth/logout' 204 -Csrf
    Call-Api $outsiderSession Get '/api/auth/me' 401
    Call-Api $outsiderSession Post '/api/auth/login' 204 $outsider -Csrf
    Call-Api $outsiderSession Get '/api/auth/me' 200 | Out-Null
    Call-Api $outsiderSession Post '/api/auth/logout' 204 -Csrf
    Call-Api $outsiderSession Get '/api/auth/me' 401
    foreach ($attempt in 1..5) {
        Call-Api $outsiderSession Post '/api/auth/login' 401 @{ email = $outsider.email; password = 'wrong-password' } -Csrf
    }
    Call-Api $outsiderSession Post '/api/auth/login' 401 $outsider -Csrf
    'Authentication, anti-forgery, account lockout, tenant isolation, and membership role checks passed.'
} finally {
    if (!$api.HasExited) { Stop-Process -Id $api.Id }
    $fixtureName = "Validation $run"
    $sql = @"
SET XACT_ABORT ON;
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected database', 1;
BEGIN TRANSACTION;
DECLARE @fixture uniqueidentifier = (SELECT Id FROM dbo.Organizations WHERE Name = '$fixtureName');
DELETE FROM dbo.OutboxMessages WHERE OrganizationId = @fixture;
DELETE FROM dbo.Notifications WHERE OrganizationId = @fixture;
DELETE FROM dbo.LeadActivities WHERE OrganizationId = @fixture;
DELETE FROM dbo.Leads WHERE OrganizationId = @fixture;
DELETE FROM dbo.ApprovalRequests WHERE OrganizationId = @fixture;
DELETE FROM dbo.WorkflowStepExecutions WHERE OrganizationId = @fixture;
DELETE FROM dbo.UsageReservations WHERE OrganizationId = @fixture;
DELETE FROM dbo.WorkflowExecutions WHERE OrganizationId = @fixture;
DELETE FROM dbo.WorkflowSteps WHERE OrganizationId = @fixture;
DELETE FROM dbo.WorkflowVersions WHERE OrganizationId = @fixture;
DELETE FROM dbo.Workflows WHERE OrganizationId = @fixture;
DELETE FROM dbo.UsageCounters WHERE OrganizationId = @fixture;
DELETE FROM dbo.OrganizationPayments WHERE OrganizationId = @fixture;
DELETE FROM dbo.BillingPeriods WHERE OrganizationId = @fixture;
DELETE FROM dbo.OrganizationSubscriptions WHERE OrganizationId = @fixture;
DELETE FROM dbo.AutomationPlans WHERE Name = '$fixtureName';
DELETE FROM dbo.WebhookEvents WHERE OrganizationId = @fixture;
DELETE FROM dbo.AuditLogs WHERE OrganizationId = @fixture;
DELETE FROM dbo.OrganizationMembers WHERE OrganizationId = @fixture;
DELETE FROM dbo.Organizations WHERE Id = @fixture;
DELETE FROM dbo.AspNetUsers WHERE Email IN ('$($owner.email)', '$($outsider.email)');
COMMIT;
"@
    sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $sql | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Fixture teardown failed' }
}
