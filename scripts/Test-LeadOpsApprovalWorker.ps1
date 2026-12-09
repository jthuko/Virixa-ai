# Runs inside the isolated fixture owned by verify-auth-and-tenancy.ps1.
function Invoke-WorkerFixtureSql([string]$Query) {
    $result = & sqlcmd -S localhost -E -C -I -b -W -h -1 -d VirixaAI_Validation -Q ("SET NOCOUNT ON; IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1; " + $Query)
    if ($LASTEXITCODE -ne 0) { throw 'Worker reliability SQL failed.' }
    return @($result | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

function Wait-WorkerFixture([string]$Execution, [string]$Expected, [int]$Seconds = 15) {
    $deadline = [datetime]::UtcNow.AddSeconds($Seconds)
    do {
        $state = Invoke-WorkerFixtureSql "SELECT Status FROM dbo.WorkflowExecutions WHERE OrganizationId='$organizationId' AND Id='$Execution';"
        if ($state -eq $Expected) { return }
        Start-Sleep -Milliseconds 200
    } while ([datetime]::UtcNow -lt $deadline)
    throw "Expected worker state $Expected, received $state."
}

function New-WorkerFixture([string]$Case) {
    $data = Call-Api $ownerSession Post $intake 200 @{ name = "Reliability $Case"; email = "$Case@worker.example.test" } -Csrf -OperationKey "$run-worker-$Case" | ConvertFrom-Json
    $executionPath = "$path/leadops/executions/$($data.executionId)"
    $pending = Call-Api $ownerSession Get $executionPath 200 | ConvertFrom-Json
    return @{ Id = $data.executionId; Path = $executionPath; Approval = $pending.approvals[0].id }
}

function Approve-WorkerFixture($Case) {
    Call-Api $ownerSession Post "$path/leadops/approvals/$($Case.Approval)/decision" 204 @{ decision = 'Approved'; reason = 'Worker reliability fixture' } -Csrf
}

function Set-WorkerActivity($Case, [bool]$Blocked) {
    $previous, $next = if ($Blocked) { 'ApprovalRequested', 'ApprovalFixturePaused' } else { 'ApprovalFixturePaused','ApprovalRequested' }
    Invoke-WorkerFixtureSql "UPDATE dbo.LeadActivities SET ActivityType='$next' WHERE OrganizationId='$organizationId' AND WorkflowExecutionId='$($Case.Id)' AND ActivityType='$previous'; IF @@ROWCOUNT <> 1 THROW 51001, 'Unexpected approval activity', 1;" | Out-Null
}

Invoke-WorkerFixtureSql "UPDATE dbo.AutomationPlans SET MonthlyWorkflowExecutions=20 WHERE Name='Validation $run';" | Out-Null

$transient = New-WorkerFixture 'transient'
Set-WorkerActivity $transient $true
Approve-WorkerFixture $transient
Wait-WorkerFixture $transient.Id 'RetryScheduled'
Set-WorkerActivity $transient $false
Stop-Process -Id $api.Id
$api.WaitForExit()
$api = Start-Process dotnet -ArgumentList ('"' + $ApiAssembly + '"') -WorkingDirectory $root -WindowStyle Hidden -PassThru
Wait-WorkerFixture $transient.Id 'Succeeded'

$permanent = New-WorkerFixture 'permanent'
Set-WorkerActivity $permanent $true
Approve-WorkerFixture $permanent
Wait-WorkerFixture $permanent.Id 'Failed' 30
$attempts = @(Invoke-WorkerFixtureSql @"
SELECT CONCAT(JSON_VALUE(MetadataJson,'$.attempt'),':',COALESCE(CONVERT(varchar(8),DATEDIFF(second, CreatedAt, TRY_CONVERT(datetimeoffset, JSON_VALUE(MetadataJson,'$.nextAttemptAt')))),'-'))
FROM dbo.AuditLogs WHERE OrganizationId='$organizationId' AND EntityId='$($permanent.Id)'
AND Action IN ('LeadOpsFinalizationRetryScheduled','LeadOpsFinalizationFailed') ORDER BY CreatedAt;
"@)
if (($attempts -join ',') -ne '1:3,2:6,3:-') { throw "Unexpected attempt schedule: $attempts" }

$cancelled = New-WorkerFixture 'retry-cancel'
Set-WorkerActivity $cancelled $true
Approve-WorkerFixture $cancelled
Wait-WorkerFixture $cancelled.Id 'RetryScheduled'
Call-Api $ownerSession Post "$($cancelled.Path)/cancel" 204 -Csrf
Call-Api $ownerSession Post "$($cancelled.Path)/cancel" 204 -Csrf
Wait-WorkerFixture $cancelled.Id 'Cancelled'

$expires = New-WorkerFixture 'entitlement-expired'
Set-WorkerActivity $expires $true
Approve-WorkerFixture $expires
Wait-WorkerFixture $expires.Id 'RetryScheduled'
Set-WorkerActivity $expires $false
Invoke-WorkerFixtureSql @"
DECLARE @past datetimeoffset=DATEADD(day,-2,SYSUTCDATETIME()), @end datetimeoffset=DATEADD(day,-1,SYSUTCDATETIME());
UPDATE dbo.OrganizationSubscriptions SET CurrentPeriodStart=@past,CurrentPeriodEnd=@end WHERE OrganizationId='$organizationId';
UPDATE dbo.BillingPeriods SET StartsAt=@past,EndsAt=@end WHERE OrganizationId='$organizationId';
"@ | Out-Null
Wait-WorkerFixture $expires.Id 'Failed'
Invoke-WorkerFixtureSql @"
UPDATE period SET StartsAt=DATEADD(minute,-1,payment.CreatedAt),EndsAt=DATEADD(hour,1,SYSUTCDATETIME())
FROM dbo.BillingPeriods period JOIN dbo.OrganizationPayments payment ON payment.OrganizationSubscriptionId=period.OrganizationSubscriptionId
WHERE period.OrganizationId='$organizationId';
UPDATE subscription SET CurrentPeriodStart=period.StartsAt,CurrentPeriodEnd=period.EndsAt
FROM dbo.OrganizationSubscriptions subscription JOIN dbo.BillingPeriods period ON period.OrganizationSubscriptionId=subscription.Id
WHERE subscription.OrganizationId='$organizationId';
"@ | Out-Null

$revoked = New-WorkerFixture 'approver-revoked'
Set-WorkerActivity $revoked $true
Approve-WorkerFixture $revoked
Wait-WorkerFixture $revoked.Id 'RetryScheduled'
Set-WorkerActivity $revoked $false
Invoke-WorkerFixtureSql "UPDATE dbo.OrganizationMembers SET Status='Removed' WHERE OrganizationId='$organizationId' AND UserId='$($ownerAccount.id)';" | Out-Null
Wait-WorkerFixture $revoked.Id 'Failed'
Invoke-WorkerFixtureSql "UPDATE dbo.OrganizationMembers SET Status='Active' WHERE OrganizationId='$organizationId' AND UserId='$($ownerAccount.id)';" | Out-Null

foreach ($fixture in @($expires,$revoked)) {
    $result = Call-Api $ownerSession Get $fixture.Path 200 | ConvertFrom-Json
    if ($result.execution.errorMessage -ne 'EligibilityChanged' -or $result.approvals[0].status -ne 'Approved') {
        throw 'The approval outcome and continuation eligibility were not recorded separately.'
    }
}
$charges = Invoke-WorkerFixtureSql "SELECT SUM(ConsumedWorkflowUnits) FROM dbo.UsageReservations WHERE OrganizationId='$organizationId';"
if ($charges -ne '12') { throw "Expected 12 original workflow charges, received $charges." }
'Approval reliability passed for transient and permanent failures, restart during retry, exact retry schedule, cancellation, entitlement expiration, and approver revocation.'

