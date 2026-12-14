[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$script:UatAssembly = Join-Path $script:UatState 'cli\Virixa.Api.dll'
if (-not (Test-Path -LiteralPath $script:UatAssembly)) { Build-UatApi }
Invoke-UatCommand 'benchmark'
$credentials = @(Import-Clixml -LiteralPath $script:UatCredentials)
$actors = foreach ($email in @('owner@virixa.test','external@virixa.test')) {
    $entry = $credentials | Where-Object UserName -eq $email
    @{ email = $email; password = $entry.GetNetworkCredential().Password }
}
$processInfo = Get-Content -Raw -LiteralPath (Join-Path $script:UatState 'backend.process.json') | ConvertFrom-Json
$process = Get-Process -Id $processInfo.Id -ErrorAction Stop
if ($process.StartTime.ToUniversalTime().Ticks.ToString() -ne $processInfo.StartTicks) { throw 'The managed API PID changed.' }
$cpuBefore = $process.CPU
@{ api = Get-UatApiUrl; credentials = @($actors) } | ConvertTo-Json -Depth 6 -Compress |
    & node (Join-Path $script:UatRoot 'tests\LeadOps.Benchmark\benchmark.mjs')
if ($LASTEXITCODE -ne 0) { throw 'Synthetic benchmark failed.' }
$process.Refresh()
Write-Host ("API CPU seconds during run: {0:N2}. API peak working set since startup: {1:N1} MiB." -f ($process.CPU - $cpuBefore), ($process.PeakWorkingSet64 / 1MB))
