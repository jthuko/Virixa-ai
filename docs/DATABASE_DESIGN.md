# Database design

The new SQL Server schema is additive. Keep historical video tables and the InitialCreate migration intact. Use AutomationPlans, OrganizationSubscriptions, OrganizationPayments and OrganizationCreditTransactions alongside the corresponding legacy tables. Seed no business plan prices. Accounts use ASP.NET Core Identity tables independently of the legacy Users table.

Tenant-scoped rows carry OrganizationId. Compound references enforce tenant alignment and bind execution versions to the same workflow. Membership is unique per organization and account, and assignment references require a membership in the same organization. The application still must enforce membership status, step-to-current-version consistency and organization access for all reads and writes. User identifiers in audit history are retained as actor identifiers.

Use decimal(18,2) for payments/prices, decimal(18,6) for usage and credits and decimal(19,8) for measured provider costs. DateTimeOffset preserves timestamp offsets. Write UTC values in application services. Restricted deletion protects billing and execution history. Use retention jobs with explicit policy rather than cascade deletes. Rowversion protects quota, grant and state transitions against stale writes.

Billing periods, credit grants and reservation allocations extend the proposed schema. They let a reservation hold slices of distinct expiring grants and tie debits to a specific paid period. Service transactions must validate period bounds, active subscription, nonnegative balances and caps. SQL checks supplement those transactions. Business idempotency keys cover intake, execution, payment provider identifiers, reservations and provider operations. Provider billing events can be recorded in WebhookEvents after verifying the provider signature and resolving the organization. Outbox records and leases support durable delivery. AI/Stripe runtime services belong to later milestones.

```mermaid
erDiagram
    ORGANIZATION ||--o{ ORGANIZATIONMEMBER : relates
    ACCOUNT ||--o{ ORGANIZATIONMEMBER : relates
    ORGANIZATION ||--o{ ORGANIZATIONSUBSCRIPTION : relates
    AUTOMATIONPLAN ||--o{ ORGANIZATIONSUBSCRIPTION : relates
    ORGANIZATIONSUBSCRIPTION ||--o{ ORGANIZATIONPAYMENT : relates
    ORGANIZATIONSUBSCRIPTION ||--o{ BILLINGPERIOD : relates
    BILLINGPERIOD ||--o{ USAGECOUNTER : relates
    BILLINGPERIOD ||--o{ ORGANIZATIONCREDITTRANSACTION : relates
    BILLINGPERIOD ||--o{ CREDITGRANT : relates
    BILLINGPERIOD ||--o{ USAGERESERVATION : relates
    WORKFLOWEXECUTION ||--o{ USAGERESERVATION : relates
    USAGERESERVATION ||--o{ RESERVATIONALLOCATION : relates
    CREDITGRANT ||--o{ RESERVATIONALLOCATION : relates
    WORKFLOWEXECUTION ||--o{ AIUSAGELOG : relates
    WORKFLOWSTEPEXECUTION ||--o{ AIUSAGELOG : relates
    ORGANIZATION ||--o{ WORKFLOW : relates
    WORKFLOWTEMPLATE ||--o{ WORKFLOW : relates
    WORKFLOW ||--o{ WORKFLOWVERSION : relates
    WORKFLOWVERSION ||--o{ WORKFLOWSTEP : relates
    WORKFLOW ||--o{ WORKFLOWTRIGGER : relates
    WORKFLOW ||--o{ WORKFLOWEXECUTION : relates
    WORKFLOWVERSION ||--o{ WORKFLOWEXECUTION : relates
    WORKFLOWEXECUTION ||--o{ WORKFLOWSTEPEXECUTION : relates
    WORKFLOWSTEP ||--o{ WORKFLOWSTEPEXECUTION : relates
    ORGANIZATION ||--o{ INTEGRATIONCONNECTION : relates
    INTEGRATION ||--o{ INTEGRATIONCONNECTION : relates
    WORKFLOWEXECUTION ||--o{ APPROVALREQUEST : relates
    WORKFLOWSTEPEXECUTION ||--o{ APPROVALREQUEST : relates
    ORGANIZATIONMEMBER ||--o{ APPROVALREQUEST : relates
    ORGANIZATION ||--o{ AUDITLOG : relates
    ORGANIZATIONMEMBER ||--o{ NOTIFICATION : relates
    ORGANIZATION ||--o{ WEBHOOKEVENT : relates
    ORGANIZATION ||--o{ OUTBOXMESSAGE : relates
    ORGANIZATION ||--o{ LEAD : relates
    ORGANIZATIONMEMBER ||--o{ LEAD : relates
    LEAD ||--o{ LEADACTIVITY : relates
    WORKFLOWEXECUTION ||--o{ LEADACTIVITY : relates
    ORGANIZATION ||--o{ LEADQUALIFICATIONRULE : relates
```

## Migration verification

From the repository root, use the installed EF 9 tooling. Point ConnectionStrings__DefaultConnection at a reviewed SQL Server target. Never put credentials in the command line or commit them.

```powershell
dotnet ef migrations has-pending-model-changes --project backend/Virixa.Api.csproj
dotnet ef migrations script 20260705141919_InitialCreate 20261202015737_BusinessAutomationFoundation --idempotent --project backend/Virixa.Api.csproj
dotnet ef migrations list --project backend/Virixa.Api.csproj
```

The script above is for a target with InitialCreate applied. Use a baseline of 0 when reviewing a fresh target. InitialCreate includes retired catalog rows for historical consistency. The list command needs database access to determine applied status. After inspecting the generated SQL and confirming the target, the deployment command is `dotnet ef database update 20261202015737_BusinessAutomationFoundation --project backend/Virixa.Api.csproj`. Do not run it as part of this pivot.

## Phase 5 validation findings

The full forward chain generates 36 new tables, nine legacy tables and EF migration history. The [complete table inventory and recommended schema corrections](PHASE_5_VALIDATION.md) distinguish offline SQL review from deployed verification. There was no LocalDB runtime or accessible local SQL engine, so the isolated validation database has not been created.

The main corrections are compound parent keys for step-to-version, AI usage-to-execution and reservation allocation-to-billing period consistency. Add credit positivity and period bounds, define how active subscription overlap is prevented, and treat rowversion as a supplement to atomic transactions. Explicitly map the three legacy decimals to their existing decimal(18,2) store type in a separately reviewed change. Keep the historical migrations as written.

For the isolated deployment, scope DefaultConnection to the local server and verify the Initial Catalog is exactly VirixaAI_Validation before running the complete chain. Verify both migration history records, all expected tables, clustered and nonclustered indexes, FKs and unique constraints, and zero rows in AutomationPlans. Keep the validation database for subsequent testing.
