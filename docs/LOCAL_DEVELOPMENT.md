# Local development

Use the installed SQL Server, Node.js, npm and n8n. The local validation catalog is VirixaAI_Validation. Review migration SQL before applying it to any SQL Server catalog.

Run the backend from the repository root in PowerShell.

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=VirixaAI_Validation;Integrated Security=True;TrustServerCertificate=True'
$env:Usage__PlatformDailyWorkflowLimit = '25'
dotnet run --project backend --launch-profile http
```

The limit in this example is a local operational workflow cap. Use an approved capacity limit for deployed environments. A paid subscription and tenant allowance are still required.

In a second terminal, run the frontend.

```powershell
Set-Location frontend
$env:NEXT_PUBLIC_API_URL = 'http://localhost:5000'
npm.cmd run dev
```

Use http://localhost:3000. Keep the frontend and API hostnames aligned for same-site cookies. The validation scripts launch their own loopback APIs on ports 5198 and 5199 and temporarily enable explicitly tagged isolated fixtures. Ordinary Development startup leaves fixture entitlement disabled.

The existing n8n instance runs on http://localhost:5678. See [n8n integration](N8N_INTEGRATION.md) and [Phase 6 verification](PHASE_6_VALIDATION.md).

For manual deterministic LeadOps testing, follow the [local acceptance guide](LEADOPS_USER_ACCEPTANCE_GUIDE.md), which includes setup for an isolated, expiring validation entitlement.

## Reusable LeadOps UAT

Run `./scripts/Start-LeadOpsTestEnvironment.ps1 -InitializeFixtures` in PowerShell from the repository root. The launcher checks the local catalog and migration history, discovers the backend HTTP profile, launches the configured frontend, and reports the URLs. Run `./scripts/Test-LeadOpsEnvironment.ps1` against the started stack. See [UAT configuration](LEADOPS_TEST_ENVIRONMENT_SPECIFICATION.md) and [account access](LEADOPS_TEST_ACCOUNTS.md).

