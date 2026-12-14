[CmdletBinding()]
param([switch]$InitializeFixtures, [switch]$RestartApi, [ValidateSet(3000,3002)][int]$FrontendPort = 3000)

. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
Get-Command dotnet,node,npm.cmd,sqlcmd -ErrorAction Stop | Out-Null
$frontend = Join-Path $script:UatRoot 'frontend'
if (-not (Test-Path -LiteralPath (Join-Path $frontend 'node_modules\next\package.json'))) {
    throw 'Frontend dependencies are missing. Run npm ci in frontend before starting UAT.'
}
$dev = (Get-Content -Raw -LiteralPath (Join-Path $frontend 'package.json') | ConvertFrom-Json).scripts.dev
if ($dev -ne 'next dev') { throw 'Review the changed frontend development command before using the UAT launcher.' }

function Find-UatProcess([string]$Name, [string]$Url, [string]$HealthPath) {
    $recordPath = Join-Path $script:UatState "$Name.process.json"
    if (Test-Path -LiteralPath $recordPath) {
        $record = Get-Content -Raw -LiteralPath $recordPath | ConvertFrom-Json
        $process = Get-Process -Id $record.Id -ErrorAction SilentlyContinue
        if ($process -and $process.StartTime.ToUniversalTime().Ticks.ToString() -eq $record.StartTicks) {
            if ($record.Url -ne $Url -or -not (Test-UatHttp "$Url$HealthPath")) {
                throw "$Name is already managed by the launcher at $($record.Url), but it is not ready at $Url."
            }
            return $process
        }
    }
    if (Test-UatPort ([uri]$Url).Port) { throw "The port for $Url is already occupied by another listener." }
}

function Start-UatProcess([string]$Name, [string]$Url, [string]$HealthPath, [hashtable]$Parameters) {
    $process = Start-Process @Parameters -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $script:UatState "$Name.log") -RedirectStandardError (Join-Path $script:UatState "$Name-error.log")
    @{ Id = $process.Id; StartTicks = $process.StartTime.ToUniversalTime().Ticks.ToString(); Url = $Url } |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $script:UatState "$Name.process.json")
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        if (Test-UatHttp "$Url$HealthPath") { return }
        if ($process.HasExited) { break }
        Start-Sleep -Milliseconds 500
    }
    throw "$Name failed to start at $Url. See the logs in $script:UatState."
}

Set-UatConfiguration
$apiUrl = Get-UatApiUrl
$frontendUrl = "http://localhost:$FrontendPort"
New-Item -ItemType Directory -Path $script:UatState -Force | Out-Null
$startupLock = [IO.File]::Open((Join-Path $script:UatState 'startup.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
try {
    $backend = Find-UatProcess 'backend' $apiUrl '/Health'
    $web = Find-UatProcess 'frontend' $frontendUrl '/login'
    if ($backend -and ($RestartApi -or $InitializeFixtures)) {
        Stop-Process -Id $backend.Id
        $backend.WaitForExit()
        $backend = $null
    }
    if (-not $backend) { Build-UatApi }
    Invoke-UatCommand 'check'
    if ($InitializeFixtures) { & (Join-Path $PSScriptRoot 'Initialize-LeadOpsTestEnvironment.ps1') -UseExistingBuild }

    if (-not $backend) {
        $env:ASPNETCORE_URLS = $apiUrl
        $workflow = Get-UatSignedWorkflow
        if ($workflow) {
            foreach ($source in @('webhook','website-form')) {
                $name = "LeadOps__IntakeKeys__88bb02fdc9aa4c5fbec7000000000001__$($workflow.ToString('N'))__$source"
                [Environment]::SetEnvironmentVariable($name, (Get-UatIntakeSecret $source -Create))
            }
        }
        Start-UatProcess 'backend' $apiUrl '/Health' @{
            FilePath = 'dotnet'; ArgumentList = ('"' + $script:UatAssembly + '"')
            WorkingDirectory = Join-Path $script:UatRoot 'backend'
        }
    }
    if (-not $web) {
        $env:NEXT_PUBLIC_API_URL = $apiUrl
        Start-UatProcess 'frontend' $frontendUrl '/login' @{
            FilePath = 'npm.cmd'; ArgumentList = "run dev -- --hostname localhost --port $FrontendPort"
            WorkingDirectory = $frontend
        }
    }
    Write-Host "Application $frontendUrl/login"
    Write-Host "API $apiUrl"
    if (Test-UatHttp "$apiUrl/Health/n8n") { Write-Host 'Local n8n health passed.' }
    else { Write-Warning 'Local n8n is unavailable. Deterministic LeadOps is available.' }
} finally { $startupLock.Dispose() }
