[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
Set-UatConfiguration
$apiUrl = Get-UatApiUrl
$org = '88bb02fd-c9aa-4c5f-bec7-000000000001'
$state = $script:UatState
$managed = Get-Content -Raw -LiteralPath (Join-Path $state 'backend.process.json') | ConvertFrom-Json
$running = Get-Process -Id $managed.Id -ErrorAction Stop
if ($running.StartTime.ToUniversalTime().Ticks.ToString() -ne $managed.StartTicks) { throw 'Managed API PID changed.' }
$testOrigins = @($apiUrl,'http://127.0.0.1:5195','http://127.0.0.1:5196','http://127.0.0.1:5197')
foreach ($origin in $testOrigins[1..3]) {
    if (Test-UatPort ([uri]$origin).Port) { throw "Test port for $origin is occupied." }
}

function Read-LeaseSql([string]$Query) {
    $data = & sqlcmd -S localhost -E -C -I -b -W -h -1 -d VirixaAI_Validation -Q ("SET NOCOUNT ON; " + $Query)
    if ($LASTEXITCODE -ne 0) { throw 'Lease fixture SQL failed.' }
    return ($data | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}
function Start-LeaseApi([string]$Origin, [bool]$Worker, [int]$Timeout = 3) {
    $env:ASPNETCORE_URLS = $Origin
    $env:LeadOps__WorkerEnabled = $Worker.ToString().ToLowerInvariant()
    $env:LeadOps__WorkerTimeoutSeconds = "$Timeout"
    $env:LeadOps__WorkerLeaseSeconds = '9'
    $env:LeadOps__WorkerConcurrency = '1'
    $env:LeadOps__GlobalWorkerConcurrency = '2'
    $env:LeadOps__OrganizationWorkerConcurrency = '1'
    $port = ([uri]$Origin).Port
    Start-Process dotnet -ArgumentList ('"' + $script:UatAssembly + '"') -WorkingDirectory (Join-Path $script:UatRoot 'backend') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $state "lease-$port.log") -RedirectStandardError (Join-Path $state "lease-$port-error.log")
}
function Wait-LeaseFixture([scriptblock]$Predicate, [string]$Label, [int]$Seconds = 18) {
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds($Seconds)
    do {
        $result = & $Predicate
        if ($result) { return $result }
        Start-Sleep -Milliseconds 150
    } while ([DateTimeOffset]::UtcNow -lt $deadline)
    throw "$Label timed out."
}
function Hold-UatOrganization([int]$Seconds) {
    $resource = 'Virixa:LeadOps:' + $org.Replace('-','')
    $job = Start-Job -ArgumentList $resource,$Seconds -ScriptBlock {
        param($Lock,$Delay)
        $wait = '00:00:{0:00}' -f $Delay
        $query = "SET NOCOUNT ON; IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000,'Unexpected catalog',1; DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='$Lock',@LockMode='Exclusive',@LockOwner='Session',@LockTimeout=10000; IF @r<0 THROW 51001,'Lock failed',1; WAITFOR DELAY '$wait';"
        & sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $query
        if ($LASTEXITCODE -ne 0) { throw 'Isolation lock failed.' }
    }
    Wait-LeaseFixture { (Read-LeaseSql "SELECT APPLOCK_TEST('public','$resource','Exclusive','Session');") -eq '0' } 'Tenant lock' | Out-Null
    return $job
}

$processes = @()
$jobs = @()
Stop-Process -Id $running.Id
$running.WaitForExit()
try {
    $admission = Start-LeaseApi $testOrigins[0] $false
    $processes += $admission
    Wait-LeaseFixture { Test-UatHttp "$apiUrl/Health" } 'Validation admission API' | Out-Null
    $email = "lease-$([guid]::NewGuid().ToString('N'))@summit.example.test"
    $receipt = & (Join-Path $PSScriptRoot 'Submit-TestLead.ps1') -Name 'Abandoned lease fixture' -Email $email -Async
    $execution = [guid]$receipt.executionId
    $jobs += Hold-UatOrganization 8
    $first = Start-LeaseApi $testOrigins[1] $true 4
    $processes += $first
    $key = 'leadops-intake:' + $execution.ToString('N')
    $firstOwner = Wait-LeaseFixture {
        Read-LeaseSql "SELECT LeaseOwnerId FROM dbo.OutboxMessages WHERE OrganizationId='$org' AND OperationKey='$key' AND LeaseOwnerId IS NOT NULL;"
    } 'Worker claim'
    if ($first.HasExited) { throw 'First worker exited before the interruption test.' }
    Stop-Process -Id $first.Id
    $first.WaitForExit()
    $second = Start-LeaseApi $testOrigins[2] $true
    $third = Start-LeaseApi $testOrigins[3] $true
    $processes += @($second,$third)
    Wait-LeaseFixture { (Read-LeaseSql "SELECT Status FROM dbo.WorkflowExecutions WHERE OrganizationId='$org' AND Id='$execution';") -eq 'Succeeded' } 'Expired lease recovery' 30 | Out-Null
    $checks = Read-LeaseSql "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Leads WHERE OrganizationId='$org' AND Email='$email'),':',(SELECT SUM(ConsumedWorkflowUnits) FROM dbo.UsageReservations WHERE OrganizationId='$org' AND WorkflowExecutionId='$execution'),':',(SELECT Attempts FROM dbo.OutboxMessages WHERE OrganizationId='$org' AND OperationKey='$key' AND LeaseOwnerId IS NULL AND DispatchedAt IS NOT NULL));"
    if ($checks -ne '1:1:1' -or -not $firstOwner) { throw "Recovered lease produced unexpected side effects: $checks" }
    Write-Host 'Two competing workers recovered an interrupted SQL lease with one lead, one completion attempt and one workflow charge.'
} finally {
    foreach ($job in $jobs) {
        Wait-Job -Job $job -Timeout 10 | Out-Null
        Receive-Job -Job $job -ErrorAction Continue | Out-Null
        Remove-Job -Job $job -Force
    }
    foreach ($process in $processes) {
        if (-not $process.HasExited) { Stop-Process -Id $process.Id; $process.WaitForExit() }
    }
    Remove-Item Env:LeadOps__WorkerEnabled,Env:LeadOps__WorkerTimeoutSeconds,Env:LeadOps__WorkerLeaseSeconds,Env:LeadOps__WorkerConcurrency,Env:LeadOps__GlobalWorkerConcurrency,Env:LeadOps__OrganizationWorkerConcurrency -ErrorAction SilentlyContinue
    & (Join-Path $PSScriptRoot 'Start-LeadOpsTestEnvironment.ps1')
}

