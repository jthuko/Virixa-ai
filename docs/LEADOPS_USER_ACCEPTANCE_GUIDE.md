# LeadOps local acceptance guide

Use the isolated `VirixaAI_Validation` SQL Server database with the reviewed migrations already applied. In a PowerShell terminal at the repository root, start the API:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=VirixaAI_Validation;Integrated Security=True;TrustServerCertificate=True'
$env:Usage__PlatformDailyWorkflowLimit = '25'
$env:LeadOps__EnableValidationEntitlements = 'true'
dotnet run --project backend --launch-profile http
```

In another terminal at the repository root, start the frontend:

```powershell
Set-Location frontend
$env:NEXT_PUBLIC_API_URL = 'http://localhost:5000'
npm.cmd run dev
```

## Manual deterministic LeadOps

1. Open http://localhost:3000. Register a dedicated local user, sign in, and create a dedicated test organization. Use the Organizations API or the browser network inspector to read the organization ID. Read the signed-in account ID from `GET http://localhost:5000/api/auth/me` in the same browser.
2. Open **Billing** and confirm there is no paid entitlement. For this local test only, grant the dedicated organization a temporary entitlement with the PowerShell block below. Refresh **Billing** and check that the allotted workflow units are visible.
3. Open **Workflows**. Publish a workflow named **LeadOps acceptance** with email domain `example.test`, threshold `10`, and your account email under **Assign qualified leads to**. Select **Require human approval**, then choose your email under **Approver**.
4. Open **Leads** and submit a sample lead using the published workflow and an address such as `FIRST@EXAMPLE.TEST`. Check that the lead shows a normalized address and awaits approval.
5. Open **Approvals**, find the pending request, and approve it with a decision reason. Return to the lead and confirm it is assigned. In **Executions**, open the execution and inspect the matched rule, score, attempts and result. Inspect the activity in **Leads** and check that **Usage** shows one consumed workflow unit.
6. Submit the same email again. Check that the existing lead is returned and usage stays at one. Submit a second address and reject its approval. Verify the second execution is rejected.
7. Sign in as a second local user outside the organization and confirm that the first organization's data is unavailable.

Run the following from the repository root in a separate PowerShell terminal. Supply the GUID of the dedicated test organization.

```powershell
$testOrganization = [guid](Read-Host 'Dedicated validation organization ID')
$testFixture = 'virixa_fixture_' + [guid]::NewGuid().ToString('N')
$testEntitlementSql = @"
SET XACT_ABORT ON;
IF DB_NAME() <> 'VirixaAI_Validation' THROW 51000, 'Unexpected catalog', 1;
BEGIN TRANSACTION;
DECLARE @org uniqueidentifier = '$testOrganization', @plan uniqueidentifier = NEWID(),
        @sub uniqueidentifier = NEWID(), @now datetimeoffset = SYSUTCDATETIME();
IF EXISTS (SELECT 1 FROM dbo.OrganizationSubscriptions WHERE OrganizationId = @org)
    THROW 51001, 'Use a new dedicated test organization', 1;
DECLARE @start datetimeoffset = DATEADD(minute, -1, @now), @finish datetimeoffset = DATEADD(hour, 1, @now);
INSERT dbo.AutomationPlans (Id, Name, MonthlyPrice, Currency, MonthlyWorkflowExecutions, MonthlyAiCredits, MaxActiveWorkflows, MaxIntegrations, MaxTeamMembers, IsActive, CreatedAt)
VALUES (@plan, '$testFixture', 1, 'USD', 5, 0, 1, 0, 2, 1, @now);
INSERT dbo.OrganizationSubscriptions (Id, OrganizationId, AutomationPlanId, Status, CurrentPeriodStart, CurrentPeriodEnd, StripeSubscriptionId, UpdatedAt, CreatedAt)
VALUES (@sub, @org, @plan, 'Active', @start, @finish, '$testFixture', @now, @now);
INSERT dbo.BillingPeriods (Id, OrganizationId, OrganizationSubscriptionId, StartsAt, EndsAt, CreatedAt)
VALUES (NEWID(), @org, @sub, @start, @finish, @now);
INSERT dbo.OrganizationPayments (Id, OrganizationId, OrganizationSubscriptionId, Amount, Currency, Status, StripePaymentId, CreatedAt)
VALUES (NEWID(), @org, @sub, 1, 'USD', 'Succeeded', '$testFixture', @now);
COMMIT;
"@
sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -Q $testEntitlementSql
```

The fixture expires after one hour. Its payment row is simulated and the fixture requires the Development-only entitlement flag. The fixture uses the same marker as the automated suite.

## Signed intake and remaining acceptance

Run `dotnet build backend/Virixa.Api.csproj -c Release --no-restore` and then `.\docs\verify-auth-and-tenancy.ps1` from the repository root. The suite provisions its own isolated accounts, organization, and credentials. It exercises both signed sources, including concurrent replay and rollback after admission. For configuring a website server, see [server-to-server lead intake](N8N_INTEGRATION.md#server-to-server-lead-intake).

This guide covers the deterministic journey. The full Phase 6 acceptance record remains open for durable background and scheduled executions, private n8n execution, bounded AI, and browser verification.
Approved LeadOps finalization runs through the [SQL outbox worker](WORKFLOW_EXECUTION_ARCHITECTURE.md). Refresh the execution after approval to see its final status.

## Reusable Summit acceptance environment

Use `./scripts/Start-LeadOpsTestEnvironment.ps1 -InitializeFixtures` from the repository root, then open the reported application sign-in URL. Sign in as owner@virixa.test using the [protected credential retrieval steps](LEADOPS_TEST_ACCOUNTS.md). Select Summit Business Solutions in the workspace. The fixture includes real workflows, leads, approvals and an active test period. The manual fixture instructions above remain an alternative for a separate temporary tenant.

## Phase 7 refinement walkthrough

Open Setup in the authenticated workspace. Choose a business objective and source, save progress, then configure rules in Workflows. Evaluate sample data before choosing Publish and activate. Submit a synthetic inquiry using an entitled organization, check the resulting rule decisions, and select that execution to finish setup. Use the lead list to inspect activity and notes, and the notification inbox to verify assignment or approval notices. [Customer journey cases](CUSTOMER_JOURNEY_TESTING.md).
