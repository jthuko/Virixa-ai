[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$session = New-UatSession
$url = Get-UatApiUrl
$id = '88bb02fd-c9aa-4c5f-bec7-000000000001'
$root = "$url/api/organizations/$id"
$run = [guid]::NewGuid().ToString('N')
$manual = Join-Path $PSScriptRoot 'Submit-TestLead.ps1'
$signed = Join-Path $PSScriptRoot 'Submit-SignedTestLead.ps1'
$before = Invoke-RestMethod -Uri "$root/usage" -WebSession $session -TimeoutSec 10

foreach ($source in @('manual','webhook','website-form')) {
    $mail = "$run-$source@summit.example.test"
    $key = "$run-$source"
    if ($source -eq 'manual') {
        $admitted = & $manual -Name 'Queued manual smoke fixture' -Email $mail -OperationKey $key -Async
    } else {
        $admitted = & $signed -Name 'Queued signed smoke fixture' -Email $mail -Source $source -EventId $key -Async
    }
    if (-not $admitted.executionId -or $admitted.status -ne 'Queued') { throw "$source did not return a queued execution." }
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds(20)
    do {
        $details = Invoke-RestMethod -Uri "$root/leadops/executions/$($admitted.executionId)" -WebSession $session -TimeoutSec 10
        if ($details.execution.status -in @('Succeeded','Failed')) { break }
        Start-Sleep -Milliseconds 200
    } while ([DateTimeOffset]::UtcNow -lt $deadline)
    if ($details.execution.status -ne 'Succeeded' -or $details.execution.triggerType -ne $source -or $details.usage.workflowUnits -ne 1) {
        throw "Queued $source result: $($details.execution.status), $($details.execution.errorMessage)."
    }
    if ($source -eq 'manual') {
        $replay = & $manual -Name 'Queued manual smoke fixture' -Email $mail -OperationKey $key -Async
    } else {
        $replay = & $signed -Name 'Queued signed smoke fixture' -Email $mail -Source $source -EventId $key -Async
    }
    if (-not $replay.duplicate -or $replay.executionId -ne $admitted.executionId) { throw "Queued $source replay mismatch." }
    Write-Host "Queued $source execution and replay passed."
}
$after = Invoke-RestMethod -Uri "$root/usage" -WebSession $session -TimeoutSec 10
if ($after.workflowsConsumed -ne $before.workflowsConsumed + 3 -or $after.aiCreditsAvailable -ne $before.aiCreditsAvailable) {
    throw 'Queued intake charged an unexpected amount.'
}

