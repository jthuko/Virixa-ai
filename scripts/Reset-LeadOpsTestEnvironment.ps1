[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'High')]
param([switch]$ConfirmReset, [switch]$UseExistingBuild)

. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
if (-not $UseExistingBuild) {
    $script:UatAssembly = Join-Path $script:UatState 'cli\Virixa.Api.dll'
    Build-UatApi
}
Invoke-UatCommand 'plan-reset'
if (-not $ConfirmReset -or $WhatIfPreference) { return }
if ($PSCmdlet.ShouldProcess('localhost/VirixaAI_Validation fixture organizations', 'Delete and recreate the six UAT organizations and their tenant data')) {
    Invoke-UatCommand 'reset'
    & (Join-Path $PSScriptRoot 'Initialize-LeadOpsTestEnvironment.ps1') -UseExistingBuild:$UseExistingBuild
}
