[CmdletBinding()]
param([switch]$RequireFreshFixtures)
. (Join-Path $PSScriptRoot 'LeadOpsTestEnvironment.Common.ps1')
Invoke-UatCommand 'check'
$query = @"
SET NOCOUNT ON;
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1;
IF (SELECT COUNT(*) FROM dbo.Organizations WHERE Id IN (
'88bb02fd-c9aa-4c5f-bec7-000000000001','88bb02fd-c9aa-4c5f-bec7-000000000002','88bb02fd-c9aa-4c5f-bec7-000000000003',
'88bb02fd-c9aa-4c5f-bec7-000000000004','88bb02fd-c9aa-4c5f-bec7-000000000005','88bb02fd-c9aa-4c5f-bec7-000000000006')) <> 6
THROW 51001, 'Six UAT organizations required', 1;
IF (SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Email IN ('owner@virixa.test','admin@virixa.test','sales@virixa.test',
'approver@virixa.test','unpaid@virixa.test','external@virixa.test','exhausted@virixa.test','expired@virixa.test','aiexhausted@virixa.test')) <> 9
THROW 51002, 'Nine UAT accounts required', 1;
SELECT N'Six UAT organizations and nine Identity accounts verified.';
"@
& sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $query
if ($LASTEXITCODE -ne 0) { throw 'SQL fixture verification failed.' }

$apiUrl = Get-UatApiUrl
function Send-UatRequest($Session, [string]$Path, [string]$Method = 'Get', $Body, [int]$Status = 200, [string]$Key) {
    $parameters = @{ Uri = "$apiUrl$Path"; Method = $Method; WebSession = $Session; UseBasicParsing = $true; TimeoutSec = 30 }
    if ($null -ne $Body) {
        $csrf = (Send-UatRequest $Session '/api/auth/csrf').token
        $parameters.Headers = @{ 'X-CSRF-Token' = $csrf }
        if ($Key) { $parameters.Headers['Idempotency-Key'] = $Key }
        $parameters.ContentType = 'application/json'
        $parameters.Body = $Body | ConvertTo-Json -Depth 10 -Compress
    }
    try {
        $response = Invoke-WebRequest @parameters
        if ($response.StatusCode -ne $Status) { throw "Unexpected status for $Method $Path." }
        if ($response.Content) {
            $data = ConvertFrom-Json -InputObject $response.Content
            foreach ($item in $data) { Write-Output $item }
        }
    } catch {
        if ($Status -lt 400 -or -not $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne $Status) { throw }
    }
}

function SignIn-Uat([string]$Name) {
    $credential = @(Import-Clixml -LiteralPath $script:UatCredentials) | Where-Object UserName -eq "$Name@virixa.test"
    if (-not $credential) { throw "Protected credential missing for $Name." }
    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    Send-UatRequest $session '/api/auth/login' 'Post' @{ email = $credential.UserName; password = $credential.GetNetworkCredential().Password } -Status 204
    return $session
}

function Assert-Uat([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}

$owner = SignIn-Uat 'owner'
Assert-Uat ((Send-UatRequest $owner '/api/auth/me').email -eq 'owner@virixa.test') 'Owner authentication failed.'
$org = @(Send-UatRequest $owner '/api/organizations' | Where-Object name -eq 'Summit Business Solutions')
Assert-Uat ($org.Count -eq 1 -and $org[0].role -eq 'Owner') 'Summit owner membership missing.'
$root = "/api/organizations/$($org[0].id)"
$usage = Send-UatRequest $owner "$root/usage"
Assert-Uat ($usage.hasPaidEntitlement -and $usage.workflowAllowance -eq 1000 -and $usage.workflowsConsumed -ge 50 -and $usage.aiCreditAllowance -eq 100000 -and $usage.aiCreditsAvailable -ge 0 -and $usage.aiCreditsAvailable -le 100000) 'Summit entitlement or usage mismatch.'
$workflows = @(Send-UatRequest $owner "$root/leadops/workflows")
$leads = @(Send-UatRequest $owner "$root/leadops/leads?size=100")
$approvals = @(Send-UatRequest $owner "$root/leadops/approvals")
Assert-Uat ($workflows.Count -ge 3 -and $leads.Count -ge 50 -and $approvals.Count -ge 5) "Summit fixtures incomplete: $($workflows.Count) workflows, $($leads.Count) leads, $($approvals.Count) approvals."
if ($RequireFreshFixtures) {
    $pending = @($approvals | Where-Object { $_.status -eq 'Pending' -and [datetimeoffset]$_.expiresAt -gt [datetimeoffset]::UtcNow })
    Assert-Uat ($pending.Count -eq 5 -and $usage.workflowsConsumed -eq $leads.Count) 'Fresh fixtures must have five active approvals with one charged execution per lead.'
}
$external = SignIn-Uat 'external'
Send-UatRequest $external "$root/leadops/leads" -Status 404

foreach ($test in @(
    @{ Name = 'unpaid'; Status = 402 },
    @{ Name = 'expired'; Status = 402 },
    @{ Name = 'exhausted'; Status = 409 },
    @{ Name = 'aiexhausted'; Status = 200; Workflow = 'UAT / Deterministic with zero AI allowance' }
)) {
    $session = SignIn-Uat $test.Name
    $tenant = @(Send-UatRequest $session '/api/organizations')[0]
    $tenantRoot = "/api/organizations/$($tenant.id)"
    $available = @(Send-UatRequest $session "$tenantRoot/leadops/workflows")
    $selected = if ($test.Workflow) { $available | Where-Object name -eq $test.Workflow } else { $available | Select-Object -First 1 }
    $workflow = if ($selected) { $selected.id } else { [guid]::Empty }
    $result = Send-UatRequest $session "$tenantRoot/leadops/workflows/$workflow/leads" 'Post' @{ name = 'Admission verification'; email = 'uat-verification@summit.example.test' } -Status $test.Status -Key 'uat-admission-verification'
    if ($test.Status -eq 200) {
        $balance = Send-UatRequest $session "$tenantRoot/usage"
        Assert-Uat ($result.executionId -and $balance.aiCreditsAvailable -eq 0) 'Zero-AI deterministic execution failed.'
    }
}
Write-Host 'Owner login, scoped LeadOps data, paid balances, tenant isolation and four admission scenarios passed.'
