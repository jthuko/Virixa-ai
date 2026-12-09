[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
$profile = Join-Path $script:UatState 'n8n-profile'
if (-not (Test-Path -LiteralPath $profile)) { throw 'Start n8n with the dedicated n8n-profile directory first.' }
$env:N8N_USER_FOLDER = $profile
$env:N8N_DIAGNOSTICS_ENABLED = 'false'
$env:N8N_VERSION_NOTIFICATIONS_ENABLED = 'false'
$env:N8N_PERSONALIZATION_ENABLED = 'false'
$secretFile = Join-Path $script:UatState ("n8n-import-" + [guid]::NewGuid().ToString('N') + ".json")
try {
    $dispatch = Get-UatIntakeSecret 'n8n-dispatch' -Create
    Get-UatIntakeSecret 'n8n-callback' -Create | Out-Null
    $credential = @{
        id = 'VirixaLeadOpsKey1'; type = 'httpHeaderAuth'; name = 'Virixa local dispatch'
        data = @{ name = 'X-Virixa-Dispatch'; value = $dispatch }
    }
    $json = ConvertTo-Json -InputObject @($credential) -Depth 6 -Compress
    [IO.File]::WriteAllText($secretFile, $json)
    & npx.cmd --offline --yes n8n@2.8.4 import:credentials --input $secretFile
    if ($LASTEXITCODE -ne 0) { throw 'n8n credential import failed.' }
} finally {
    if (Test-Path -LiteralPath $secretFile) { Remove-Item -LiteralPath $secretFile }
}
$export = Join-Path $script:UatRoot 'docs\n8n\leadops-uat.workflow.json'
& npx.cmd --offline --yes n8n@2.8.4 import:workflow --input $export
if ($LASTEXITCODE -ne 0) { throw 'n8n workflow import failed.' }
& npx.cmd --offline --yes n8n@2.8.4 publish:workflow --id VirixaLeadOps001
if ($LASTEXITCODE -ne 0) { throw 'n8n workflow publication failed.' }
New-Item -ItemType File -Path (Join-Path $script:UatState 'n8n.ready') -Force | Out-Null
Write-Host 'The synthetic n8n workflow was published. Restart the dedicated n8n and LeadOps API processes to load the configuration.'

