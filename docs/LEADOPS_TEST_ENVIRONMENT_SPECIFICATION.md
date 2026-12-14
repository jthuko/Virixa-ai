# Local LeadOps test environment

Provisioning is Windows-only and requires the Development environment, Windows Integrated Authentication, and the local SQL Server catalog VirixaAI_Validation with reviewed migrations applied. Startup uses the backend HTTP launch profile and the frontend development command. The scripts check their own managed processes before starting new ones.

Initialize with `./scripts/Initialize-LeadOpsTestEnvironment.ps1`, or use `./scripts/Start-LeadOpsTestEnvironment.ps1 -InitializeFixtures` on a clean startup. Use `./scripts/Test-LeadOpsEnvironment.ps1` for SQL and authenticated API checks. The initializer uses stable fixture identifiers, Identity password hashing, and actual LeadOps workflow publication and intake. Repeated runs preserve passwords, workflow configurations, execution history, and consumed allowances. The simulated paid period runs for 30 days. Pending approvals use the product's normal 24-hour decision lifetime.

Summit starts with 1,000 workflow units and 100,000 simulated AI credits. The launcher configures a simulated USD 10 organization daily AI spending cap and a USD 10 platform daily cap. Seed execution consumes one workflow unit per unique admitted lead. On a fresh setup the seed creates 50 leads, three workflows and five approval requests. Generate a new inquiry on the approval workflow for a fresh decision after the seed approvals expire.

The reset script defaults to a preview and accepts -WhatIf. Deletion and reseeding require -ConfirmReset and PowerShell confirmation. Reset applies to the six fixture tenants and their tenant data, retaining Identity accounts and their protected credentials. Restart the managed API after reset to bind signed intake keys to the recreated workflow. Do not run fixture resets against personal or shared customer data.

The n8n readiness probe is advisory. Commercial licensing remains unresolved.

Explicit initialization also replenishes sample approvals when fewer than five actionable requests remain on the demo approval workflow. It creates fresh synthetic leads and normal execution charges. Existing lead history, decisions and allowance consumption are preserved.
