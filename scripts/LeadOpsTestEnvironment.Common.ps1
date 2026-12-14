$ErrorActionPreference = 'Stop'
$script:UatRoot = Split-Path -Parent $PSScriptRoot
$script:UatState = Join-Path $env:LOCALAPPDATA 'Virixa\LeadOpsUat'
$script:UatCredentials = Join-Path $script:UatState 'credentials.clixml'
$script:UatAssembly = Join-Path $script:UatState 'api\Virixa.Api.dll'
$script:UatUsers = @('owner','admin','sales','approver','unpaid','external','exhausted','expired','aiexhausted')

function Set-UatConfiguration {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=VirixaAI_Validation;Integrated Security=True;TrustServerCertificate=True'
    $env:LeadOps__EnableValidationEntitlements = 'true'
    $env:LeadOps__EnableDevelopmentAiStub = 'true'
    $env:Logging__LogLevel__Microsoft = 'Warning'
    $env:Usage__PlatformDailyWorkflowLimit = '1200'
    $env:Usage__OrganizationDailyAiCostUsd = '10'
    $env:Usage__PlatformDailyAiCostUsd = '10'
    if (Test-Path -LiteralPath (Join-Path $script:UatState 'n8n.ready')) {
        $env:LeadOps__PrivateOrchestration__Enabled = 'true'
        $env:LeadOps__PrivateOrchestration__DispatchUrl = 'http://127.0.0.1:5678/webhook/virixa-leadops-uat'
        $env:LeadOps__PrivateOrchestration__CallbackUrl = "$(Get-UatApiUrl)/api/leadops/orchestration/callback"
        $env:LeadOps__PrivateOrchestration__DispatchToken = Get-UatIntakeSecret 'n8n-dispatch'
        $env:LeadOps__PrivateOrchestration__CallbackSecret = Get-UatIntakeSecret 'n8n-callback'
    }
}

function Get-UatApiUrl {
    $path = Join-Path $script:UatRoot 'backend\Properties\launchSettings.json'
    $profile = (Get-Content -Raw -LiteralPath $path | ConvertFrom-Json).profiles.http
    $urls = @($profile.applicationUrl -split ';' | Where-Object { $_ -match '^http://localhost:\d+$' })
    if ($urls.Count -ne 1) { throw 'The HTTP launch profile must specify one localhost HTTP URL.' }
    return $urls[0]
}

function Build-UatApi {
    $project = Join-Path $script:UatRoot 'backend\Virixa.Api.csproj'
    & dotnet build $project -c Release --no-restore -o (Split-Path -Parent $script:UatAssembly)
    if ($LASTEXITCODE -ne 0) { throw 'LeadOps API build failed.' }
}

function Invoke-UatCommand([string]$Action, [hashtable]$Passwords) {
    Set-UatConfiguration
    if ($Passwords) {
        ConvertTo-Json -InputObject $Passwords -Compress | & dotnet $script:UatAssembly --leadops-uat $Action
    } else {
        & dotnet $script:UatAssembly --leadops-uat $Action
    }
    if ($LASTEXITCODE -ne 0) { throw "LeadOps UAT $Action failed." }
}

function Test-UatHttp([string]$Url) {
    try { (Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 12).StatusCode -eq 200 }
    catch { $false }
}

function Test-UatPort([int]$Port) {
    $socket = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Any, $Port)
    try { $socket.Start(); $false }
    catch [Net.Sockets.SocketException] { $true }
    finally { $socket.Stop() }
}


function Get-UatSignedWorkflow {
    $query = "SET NOCOUNT ON; SELECT CONVERT(varchar(36),WorkflowId) FROM dbo.WorkflowVersions WHERE OrganizationId='88bb02fd-c9aa-4c5f-bec7-000000000001' AND VersionNumber=1 AND JSON_VALUE(ConfigurationJson,'$.Name')='UAT / Signed webhook and website intake';"
    $result = @(& sqlcmd -S localhost -E -C -I -b -W -h -1 -d VirixaAI_Validation -Q $query | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($LASTEXITCODE -ne 0 -or $result.Count -gt 1) { throw 'Could not resolve the Summit signed workflow.' }
    if ($result.Count -eq 1) { return [guid]$result[0] }
}

function Get-UatIntakeSecret([string]$Source, [switch]$Create) {
    $path = Join-Path $script:UatState "intake-$Source.clixml"
    if ($Create -and -not (Test-Path -LiteralPath $path)) {
        $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
        try {
            $bytes = New-Object byte[] 32
            $rng.GetBytes($bytes)
            [pscredential]::new($Source, (ConvertTo-SecureString ([Convert]::ToBase64String($bytes)) -AsPlainText -Force)) |
                Export-Clixml -LiteralPath $path
            [Array]::Clear($bytes, 0, $bytes.Length)
        } finally { $rng.Dispose() }
    }
    return (Import-Clixml -LiteralPath $path).GetNetworkCredential().Password
}

function New-UatSession([string]$Account = 'owner') {
    $credential = @(Import-Clixml -LiteralPath $script:UatCredentials) | Where-Object UserName -eq "$Account@virixa.test"
    if (-not $credential) { throw "Protected credential missing for $Account." }
    $url = Get-UatApiUrl
    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $csrf = Invoke-RestMethod -Uri "$url/api/auth/csrf" -WebSession $session -TimeoutSec 10
    $body = @{ email = $credential.UserName; password = $credential.GetNetworkCredential().Password } | ConvertTo-Json -Compress
    Invoke-RestMethod -Uri "$url/api/auth/login" -Method Post -WebSession $session -Headers @{ 'X-CSRF-Token' = $csrf.token } -ContentType 'application/json' -Body $body -TimeoutSec 10 | Out-Null
    return $session
}
