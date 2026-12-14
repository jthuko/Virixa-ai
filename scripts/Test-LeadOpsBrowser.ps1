[CmdletBinding()]
param([ValidateSet(3000,3002)][int]$FrontendPort = 3000, [switch]$CapturePhase7)
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$browser = Join-Path $env:ProgramFiles 'Google\Chrome\Application\chrome.exe'
if (-not (Test-Path -LiteralPath $browser)) { throw 'Install Chrome before running browser verification.' }
$owner = @(Import-Clixml -LiteralPath $script:UatCredentials) | Where-Object UserName -eq 'owner@virixa.test'
if (-not $owner) { throw 'Provision the Summit owner first.' }
$capture = if ($CapturePhase7) { Join-Path $script:UatRoot 'docs/screenshots' }
@{ captureDirectory = $capture; browser = $browser; origin = "http://localhost:$FrontendPort"; email = $owner.UserName; password = $owner.GetNetworkCredential().Password } |
    ConvertTo-Json -Compress | & node (Join-Path $script:UatRoot 'tests\LeadOps.Browser\smoke.mjs')
if ($LASTEXITCODE -ne 0) { throw 'LeadOps browser verification failed.' }

