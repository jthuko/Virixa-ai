[CmdletBinding()]
param([switch]$InitializeWorkflow)
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')

if (Test-UatHttp 'http://127.0.0.1:5678/healthz') {
    if ($InitializeWorkflow) { throw 'The port is in use. Stop the dedicated n8n process before initializing its workflow.' }
    Write-Host 'An existing n8n instance is healthy on http://127.0.0.1:5678.'
    return
}
if (Test-UatPort 5678) { throw 'Port 5678 is occupied by another listener.' }

$env:N8N_USER_FOLDER = Join-Path $script:UatState 'n8n-profile'
$env:N8N_DIAGNOSTICS_ENABLED = 'false'
$env:N8N_VERSION_NOTIFICATIONS_ENABLED = 'false'
$env:N8N_PERSONALIZATION_ENABLED = 'false'
$env:N8N_LISTEN_ADDRESS = '127.0.0.1'
$env:N8N_PORT = '5678'
New-Item -ItemType Directory -Path $env:N8N_USER_FOLDER -Force | Out-Null
if ($InitializeWorkflow) { & (Join-Path $PSScriptRoot 'Initialize-LeadOpsN8nUat.ps1') }
$process = Start-Process npx.cmd -ArgumentList '--offline --yes n8n@2.8.4' -WorkingDirectory $script:UatState -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $script:UatState 'n8n.log') -RedirectStandardError (Join-Path $script:UatState 'n8n-error.log')
for ($attempt = 0; $attempt -lt 25; $attempt++) {
    if (Test-UatHttp 'http://127.0.0.1:5678/healthz') {
        Write-Host 'Dedicated n8n 2.8.4 is healthy at http://127.0.0.1:5678.'
        return
    }
    if ($process.HasExited) { break }
    Start-Sleep -Milliseconds 750
}
throw "Dedicated n8n failed to start. See n8n.log and n8n-error.log in $script:UatState."

