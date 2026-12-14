[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$url = Get-UatApiUrl
$owner = New-UatSession
$sales = New-UatSession 'sales'
$approver = New-UatSession 'approver'
$external = New-UatSession 'external'
$unpaid = New-UatSession 'unpaid'
$summit = '88bb02fd-c9aa-4c5f-bec7-000000000001'
$root = "$url/api/organizations/$summit/leadops"
$run = [guid]::NewGuid().ToString('N')
function Read-Local($Session, [string]$Uri) {
    Invoke-RestMethod -Uri $Uri -WebSession $Session -TimeoutSec 15
}
function Write-Local($Session, [string]$Uri, [string]$Method, $Data, [int]$Status = 200) {
    $csrf = Read-Local $Session "$url/api/auth/csrf"
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri $Uri -Method $Method -WebSession $Session -TimeoutSec 20 -Headers @{ 'X-CSRF-Token' = $csrf.token } -ContentType 'application/json' -Body ($Data | ConvertTo-Json -Depth 12 -Compress)
        if ($response.StatusCode -ne $Status) { throw "Expected HTTP $Status at $Uri." }
        if ($response.Content) { $response.Content | ConvertFrom-Json }
    } catch {
        if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne $Status) { throw }
    }
}
$workflows = Read-Local $owner "$root/workflows"
$workflow = ($workflows | Where-Object name -eq 'UAT / Deterministic qualification').id
$config = Read-Local $owner "$root/workflows/$workflow"
$config.workflowId = $workflow
$draft = "$root/workflows/draft"
Write-Local $owner $draft Put $config 204
if ((Read-Local $owner ($draft + "?workflowId=$workflow")).draft.name -ne $config.name) { throw 'Draft resume failed.' }
Write-Local $sales $draft Put $config 403
Write-Local $external $draft Put $config 404
$sample = Write-Local $owner "$root/workflows/evaluate" Post @{
    configuration = $config; source = 'manual'; lead = @{ name = 'Synthetic rule preview'; email = "$run@summit.example.test" }
}
if ($sample.score -ne 20 -or $sample.status -ne 'Assigned' -or -not $sample.evaluations[0].matched) { throw 'Rule evaluation failed.' }

$submit = Join-Path $PSScriptRoot 'Submit-TestLead.ps1'
$first = & $submit -Name "Phase 7 refinement $run" -Email "$run@summit.example.test"
$executionPath = "$root/executions/$($first.executionId)"
$oldVersion = (Read-Local $owner $executionPath).execution.workflowVersionId
Write-Local $owner "$root/workflows" Post $config | Out-Null
if ((Read-Local $owner ($draft + "?workflowId=$workflow")).draft) { throw 'Publishing did not retire the draft.' }
if ((Read-Local $owner $executionPath).execution.workflowVersionId -ne $oldVersion) { throw 'Published version changed retroactively.' }
Write-Local $owner "$root/workflows/$workflow/activation" Put @{ active = $false } 204
try {
    $list = Read-Local $owner "$root/workflows"
    if (($list | Where-Object id -eq $workflow).status -ne 'Paused') { throw 'Workflow did not pause.' }
} finally { Write-Local $owner "$root/workflows/$workflow/activation" Put @{ active = $true } 204 }

$lead = "$root/leads/$($first.leadId)"
Write-Local $sales "$lead/notes" Post @{ text = 'Synthetic employee note' } 204
if (-not ((Read-Local $owner $lead).activities | Where-Object description -eq 'Synthetic employee note')) { throw 'Note missing from timeline.' }
$members = Read-Local $owner "$url/api/organizations/$summit/members"
$admin = ($members | Where-Object email -eq 'admin@virixa.test').accountId
Write-Local $sales "$lead/assignment" Put @{ accountId = $admin } 403
Write-Local $owner "$lead/assignment" Put @{ accountId = $admin } 204
Write-Local $sales "$lead/notes" Post @{ text = 'Should not be accepted' } 403
Write-Local $external "$lead/notes" Post @{ text = 'Should not be accepted' } 404
if ((Read-Local $owner $lead).assignee -ne 'admin@virixa.test') { throw 'Reassignment was not visible.' }
if (-not (Read-Local $owner "$root/leads?source=manual&sort=score&search=$run")) { throw 'Lead search or filtering failed.' }

$fixture = & $submit -Name 'Phase 7 approver fixture' -Email "$run-approval@summit.example.test" -Workflow 'UAT / Human approval'
$list = Read-Local $approver "$root/approvals"
$approval = $list | Where-Object workflowExecutionId -eq $fixture.executionId
if ($approval.status -ne 'Pending' -or -not $approval.lead.fullName -or -not $approval.execution.workflowName) { throw 'Approval context missing.' }
$path = "$url/api/organizations/$summit/notifications"
$notice = @((Read-Local $approver $path).recent | Where-Object type -eq 'ApprovalRequested')[0]
if (-not $notice -or $notice.isRead) { throw 'Expected an unread approval notice.' }
Write-Local $sales "$path/$($notice.id)/read" Put @{} 404
Write-Local $approver "$path/$($notice.id)/read" Put @{} 204
if (-not ((Read-Local $approver $path).recent | Where-Object id -eq $notice.id).isRead) { throw 'Notification read state was not persisted.' }
$decision = "$root/approvals/$($approval.id)/decision"
Write-Local $sales $decision Post @{ decision = 'Approved'; reason = 'Unauthorized employee' } 403
Write-Local $approver $decision Post @{ decision = 'Approved'; reason = 'Synthetic Phase 7 acceptance' } 204

$setup = @{ objective = 'Assign'; source = 'manual'; workflowId = $workflow; executionId = $first.executionId; completed = $true }
Write-Local $owner "$root/onboarding" Put $setup 204
if (-not (Read-Local $owner "$root/onboarding").progress.completed) { throw 'Setup completion was not persisted.' }
$unpaidOrg = (Read-Local $unpaid "$url/api/organizations")[0].id
$unpaidPath = "$url/api/organizations/$unpaidOrg/leadops/onboarding"
$setup.workflowId = $null
$setup.executionId = $null
Write-Local $unpaid $unpaidPath Put $setup 402
$setup.completed = $false
Write-Local $unpaid $unpaidPath Put $setup 204
if ((Read-Local $unpaid $unpaidPath).progress.objective -ne 'Assign') { throw 'Unpaid setup draft was not persisted.' }
if ((Read-Local $owner "$root/overview?days=7").leads -lt 1) { throw 'Dashboard date filter returned no data.' }
Write-Host 'Onboarding, workflow draft and sample, version preservation, pause and resume, lead permissions, approval context, inbox and date-scoped dashboard passed.'

