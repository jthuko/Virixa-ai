[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$apiUrl = Get-UatApiUrl
$organization = '88bb02fd-c9aa-4c5f-bec7-000000000001'
$root = "$apiUrl/api/organizations/$organization"
$session = New-UatSession
$workflows = Invoke-RestMethod -Uri "$root/leadops/workflows" -WebSession $session
$workflow = $workflows | Where-Object name -eq 'UAT / Deterministic qualification'
$run = [guid]::NewGuid().ToString('N')
$inputBody = @{
    name = "UAT schedule $run"; workflowId = $workflow.id; timeZone = 'America/Chicago'; localTime = '13:00'
    missedPolicy = 'RunOnce'; overlapPolicy = 'Skip'; active = $true
    lead = @{ name = 'Scheduled synthetic inquiry'; email = "$run@summit.example.test" }
}
function Save-UatSchedule([string]$Method, [string]$Path) {
    $csrf = Invoke-RestMethod -Uri "$apiUrl/api/auth/csrf" -WebSession $session -TimeoutSec 10
    $parameters = @{
        Method = $Method; Uri = "$root/leadops/schedules$Path"; WebSession = $session; TimeoutSec = 10
        Headers = @{ 'X-CSRF-Token' = $csrf.token }; ContentType = 'application/json'
        Body = ($inputBody | ConvertTo-Json -Depth 6 -Compress)
    }
    Invoke-RestMethod @parameters
}
$schedule = Save-UatSchedule 'Post' ''
$id = [guid]$schedule.id
try {
    if (-not $schedule.isActive -or [datetimeoffset]$schedule.nextRunAt -le [datetimeoffset]::UtcNow) { throw 'Missing future occurrence.' }
    try { Save-UatSchedule 'Post' '' | Out-Null; throw 'Duplicate schedule accepted.' }
    catch { if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 409) { throw } }
    $query = "IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000,'Unexpected catalog',1; UPDATE dbo.WorkflowTriggers SET ConfigurationJson=JSON_MODIFY(ConfigurationJson,'$.NextRunAt',CONVERT(varchar(35),DATEADD(hour,-1,SYSDATETIMEOFFSET()),127)) WHERE OrganizationId='$organization' AND Id='$id' AND TriggerType='LeadOpsDaily'; IF @@ROWCOUNT <> 1 THROW 51001,'Unexpected test schedule',1;"
    & sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $query | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not mark the isolated schedule as due.' }
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds(20)
    do {
        $history = Invoke-RestMethod -Uri "$root/leadops/schedules/$id/history" -WebSession $session -TimeoutSec 10
        if ($history.executions.status -eq 'Succeeded') { break }
        Start-Sleep -Milliseconds 300
    } while ([DateTimeOffset]::UtcNow -lt $deadline)
    if (@($history.executions).Count -ne 1 -or $history.executions.status -ne 'Succeeded' -or $history.occurrences.outcome -ne 'Queued') {
        throw "Schedule execution mismatch: $($history | ConvertTo-Json -Depth 8 -Compress)"
    }
    $execution = Invoke-RestMethod -Uri "$root/leadops/executions/$($history.executions.id)" -WebSession $session -TimeoutSec 10
    if ($execution.usage.workflowUnits -ne 1 -or $execution.execution.triggerType -ne 'scheduled') { throw 'Scheduled usage or trigger mismatch.' }
    $external = New-UatSession 'external'
    try {
        Invoke-WebRequest -UseBasicParsing -Uri "$root/leadops/schedules/$id/history" -WebSession $external -TimeoutSec 10 | Out-Null
        throw 'External tenant has access to schedule history.'
    } catch { if (-not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 404) { throw } }
    Write-Host 'Timezone, catch-up, duplicate definition, tenant scope and one scheduled workflow charge passed.'
} finally {
    $inputBody.active = $false
    $disabled = Save-UatSchedule 'Put' "/$id"
    if ($disabled.isActive -or $disabled.nextRunAt) { throw 'Could not deactivate the UAT schedule.' }
}

