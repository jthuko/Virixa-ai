# Phase 5 validation

## SQL Server connection

The Windows host has no registered 32-bit or 64-bit SQL Server engine instances or LocalDB runtime versions. No engine, SQL Agent, or SQL Browser services were found. Neither sqlcmd nor SqlLocalDB was on PATH, and the standard SQL Server program directories yielded no engine or LocalDB executable. No SQL Server Express or LocalDB installation was found.

The checked-in backend configuration targets (localdb)\MSSQLLocalDB, database VirixaDb, with Windows Integrated Security. No connection-string environment override was present. The Windows host identity is available. SQL Windows Authentication itself could not be exercised because neither VirixaDb nor master could be reached. Both attempts reported SQL Network Interfaces error 52, unable to locate a Local Database Runtime installation, with SQL error 2 and Win32 error 2 (file not found). This failure precedes login and database selection. The existence of VirixaDb remains unverified.

Use an existing accessible local instance if one becomes available. Otherwise, obtain approval to enable the SQL Server Express LocalDB feature, or install Express if a service instance is needed. Validate the instance against master with Integrated Security before proceeding. Use a connection-string override scoped to the migration process and confirm that the database catalog is exactly VirixaAI_Validation. Leave VirixaDb and any existing application databases untouched.

## Migration review

The chain is 20260705141919_InitialCreate and 20261202015737_BusinessAutomationFoundation. EF Core 9 reported no pending model changes. The idempotent forward script from 0 to the new migration contained 46 CREATE TABLE statements (36 new, nine legacy, plus EF history), 53 FK clauses and 72 explicit CREATE INDEX statements, excluding indexes created implicitly by primary and alternate keys. The review found no DROP TABLE, DELETE FROM, TRUNCATE TABLE, or ALTER TABLE DROP. The full chain inserts the historical video plan rows into legacy SubscriptionPlans and two migration history records. The new AutomationPlans catalog receives zero price rows.

VirixaAI_Validation was not created. Neither migration was executed on SQL Server. Applied history, actual tables, FKs, indexes, unique constraints, and live seed data remain unverified. Run the complete chain once connectivity is restored, verify both history rows and the SQL catalog, and leave the isolated database in place.


## Inventory of the 36 new tables

Inventory is from the generated migration, not a live catalog. A single Id means a GUID key unless the row says int. Tenant references in parentheses list the actual composite key. Required means needed for the first end-to-end, paid LeadOps release. Conditional means required only when its included operating mode is enabled. Future rows can remain empty during the first release.

| Table | Purpose | Primary key | Foreign keys | Ownership | LeadOps MVP | Future use |
|---|---|---|---|---|---|---|
| AspNetUsers | Identity accounts and normalized sign-in fields | Id | None | Global identity | Required | Shared by all products |
| AspNetRoles | Identity role catalog | Id | None | Global identity | Conditional, organization roles live in membership | Platform administration |
| AspNetUserClaims | Identity claim persistence | Id int | UserId → AspNetUsers | By global account | Conditional | Account claims |
| AspNetUserLogins | External Identity logins | LoginProvider + ProviderKey | UserId → AspNetUsers | By global account | Future | Federated sign-in |
| AspNetUserRoles | Global account-role links | UserId + RoleId | UserId → AspNetUsers, RoleId → AspNetRoles | By global account | Conditional | Platform roles |
| AspNetUserTokens | Identity provider token persistence | UserId + LoginProvider + Name | UserId → AspNetUsers | By global account | Conditional | Identity token flows |
| AspNetRoleClaims | Claims attached to global roles | Id int | RoleId → AspNetRoles | Global role | Conditional | Platform claims |
| Organizations | Tenant root, timezone and operational status | Id | None | Tenant root | Required | Shared |
| OrganizationMembers | Membership, tenant role and status | Id | OrganizationId → Organizations, UserId → AspNetUsers | Tenant | Required | Shared |
| AutomationPlans | Approved pricing and usage limit catalog | Id | None | Global catalog | Required | Shared |
| OrganizationSubscriptions | Paid entitlement and current period projection | Id | OrganizationId → Organizations, AutomationPlanId → AutomationPlans | Tenant | Required | Shared |
| OrganizationPayments | Provider payment history | Id | (OrganizationId, OrganizationSubscriptionId) → OrganizationSubscriptions | Tenant | Required for payment history | Shared |
| BillingPeriods | Immutable accounting window per subscription | Id | (OrganizationId, OrganizationSubscriptionId) → OrganizationSubscriptions | Tenant | Required | Shared |
| UsageCounters | Period totals and reserved units by metric | Id | (OrganizationId, BillingPeriodId) → BillingPeriods | Tenant | Required | Shared |
| OrganizationCreditTransactions | Append-oriented credit entries by period | Id | (OrganizationId, BillingPeriodId) → BillingPeriods | Tenant | Required for AI credits | Shared |
| CreditGrants | Expiring credit buckets and available balance | Id | (OrganizationId, BillingPeriodId) → BillingPeriods | Tenant | Required for AI credits | Shared |
| UsageReservations | Holds per workflow execution | Id | (OrganizationId, BillingPeriodId) → BillingPeriods, (OrganizationId, WorkflowExecutionId) → WorkflowExecutions | Tenant | Required for billable AI | Shared |
| ReservationAllocations | Splits a hold across one or more grants | Id | (OrganizationId, UsageReservationId) → UsageReservations, (OrganizationId, CreditGrantId) → CreditGrants | Tenant | Required if grants can split or expire independently | Shared |
| AiUsageLogs | Provider usage, unit costs and settlement evidence | Id | (OrganizationId, WorkflowExecutionId) → WorkflowExecutions, (OrganizationId, WorkflowStepExecutionId) → WorkflowStepExecutions | Tenant | Required for billable AI | Shared |
| WorkflowTemplates | Guided solution and workflow catalog | Id | None | Global catalog | Required, start with LeadOps only | InvoiceOps and OnboardOps |
| Workflows | Organization workflow instances | Id | OrganizationId → Organizations, WorkflowTemplateId → WorkflowTemplates | Tenant | Required | Shared |
| WorkflowVersions | Immutable published configuration revisions | Id | (OrganizationId, WorkflowId) → Workflows | Tenant | Required | Shared |
| WorkflowSteps | Ordered step definitions inside a version | Id | (OrganizationId, WorkflowVersionId) → WorkflowVersions | Tenant | Required for detailed history | Shared |
| WorkflowTriggers | Configured forms, webhooks and other sources | Id | (OrganizationId, WorkflowId) → Workflows | Tenant | Required for configured intake | Shared |
| WorkflowExecutions | Execution status, correlation and idempotency | Id | (OrganizationId, WorkflowId) → Workflows, (OrganizationId, WorkflowId, WorkflowVersionId) → WorkflowVersions | Tenant | Required | Shared |
| WorkflowStepExecutions | Step attempts, timings and status | Id | (OrganizationId, WorkflowExecutionId) → WorkflowExecutions, (OrganizationId, WorkflowStepId) → WorkflowSteps | Tenant | Required | Shared |
| Integrations | Supported provider capability catalog | Id | None | Global catalog | Conditional | CRM, mail and chat adapters |
| IntegrationConnections | Organization connection status and secret reference | Id | OrganizationId → Organizations, IntegrationId → Integrations | Tenant | Conditional for connected providers | Shared |
| ApprovalRequests | Human review, attribution and decision | Id | (OrganizationId, WorkflowExecutionId) → WorkflowExecutions, (OrganizationId, WorkflowExecutionId, WorkflowStepExecutionId) → WorkflowStepExecutions, (OrganizationId, AssignedToUserId) and (OrganizationId, ResolvedByUserId) → OrganizationMembers | Tenant | Required | Shared |
| AuditLogs | Correlated evidence of actions | Id | OrganizationId → Organizations. UserId is an attribution value with no FK. | Tenant | Required | Shared |
| Notifications | In-app user messages and read status | Id | (OrganizationId, UserId) → OrganizationMembers | Tenant | Conditional for in-app notifications | Shared |
| WebhookEvents | Source delivery tracking and replay deduplication | Id | OrganizationId → Organizations | Tenant | Required for webhooks | Provider events |
| OutboxMessages | Durable dispatch, leases and retries | Id | OrganizationId → Organizations | Tenant | Required for reliable async execution | Shared |
| Leads | Contact, qualification, status and assignment | Id | OrganizationId → Organizations, (OrganizationId, AssignedToUserId) → OrganizationMembers | Tenant | Required | LeadOps |
| LeadActivities | Lead timeline and execution linkage | Id | (OrganizationId, LeadId) → Leads, (OrganizationId, WorkflowExecutionId) → WorkflowExecutions | Tenant | Required for the lead timeline | LeadOps |
| LeadQualificationRules | Reusable organization qualification rules | Id | OrganizationId → Organizations | Tenant | Conditional if independently editable rules are needed | Reusable rule management |

## Architecture findings and recommended corrections

- Tenant isolation: compound organization FKs protect tenant relationships for scopes including organization member assignment, payment/subscription, workflow/version, approvals and leads. No row-level security or authenticated tenant query filter is implemented. Require server-resolved organization membership and tenant-scoped queries, and test cross-tenant reads and writes before enabling customer data.
- Parent consistency: a step execution can reference another step version in the same tenant. An AI usage row can independently reference an execution and a step execution from different executions in that tenant. A reservation allocation can independently reference a grant and reservation from different billing periods of the same tenant. Add composite parent keys and FKs, or remove redundant parent identifiers where a single FK can derive them. Treat these as integrity corrections before implementing execution and credit writes.
- Financial precision: current plan and payment fields use decimal(18,2), credit and usage fields decimal(18,6), and measured provider cost decimal(19,8). Constrain supported currency scale or represent arbitrary currency amounts in minor units. Inspect legacy values before changing financial schema. The three EF warnings are CreditTransaction.Amount, Payment.Amount, and SubscriptionPlan.MonthlyPrice, which lack explicit mappings and fall back to decimal(18,2). Legacy migration SQL already uses that storage type. In a separate reviewed change, specify the same precision explicitly, verify the model/snapshot diff, and avoid editing historical migrations.
- Unique constraints and indexes: verified from source and generated SQL. Tenant business keys cover memberships, workflow version numbers and step ordering, step attempt numbers, webhook deliveries, outbox operations, execution/credit/reservation idempotency, and AI operation keys. Filtered unique indexes cover optional provider subscription/payment IDs and optional lead source references. Identity normalized username and role name uniqueness are filtered. Tenant/status/time indexes support listing and dispatch. Some tenant alternate keys on leaf rows have no dependent FK and can add write overhead. Review actual query plans and remove unused indexes only after identifying the workload.
- Concurrency and reservations: six rowversion mappings cover counters, grants, reservations, workflow executions, approval requests and outbox claims. Grant availability and counters have SQL nonnegative checks. A rowversion rejects stale updates but does not coordinate all related rows. Implement single-transaction reserve/settle/release across counters, grant slices, ledger and dispatch. Require positive reservation and allocation amounts, valid period/expiry bounds, and no double settlement. Add a uniqueness or transactional exclusion rule for overlapping active subscription periods and test contention and timeout recovery.
- Idempotency: unique keys keep duplicate rows out. Persist request fingerprints, distinguish equivalent retries from a conflicting payload, scope keys to the correct origin and retain outcomes. A provider's ambiguous success must be reconciled before retrying a billable call or external action.
- Delete behavior and retention: business FKs use Restrict, while Identity uses framework cascade deletes for its dependent records. Retired video schema still has historical cascades. Use an explicit retention and anonymization path for audit and financial records and test account offboarding. Keep optional actor identifiers available for attribution under the approved retention policy.
- Timestamps: pivot columns use datetimeoffset and many CLR CreatedAt/UpdatedAt initializers call UtcNow. SQL accepts non-UTC offsets and has no general UTC default. Normalize and validate external timestamps at writes, use the organization timezone for display only, and update UpdatedAt explicitly on changes.
- Secrets: IntegrationConnections stores a CredentialReference field. A string property does not enforce secret storage. Add a server-only resolver backed by managed encryption or a secrets store, validate references and scope, use redacted DTOs/logs, and prevent any generic CRUD exposure. Identity token persistence needs an explicit token-handling policy before external providers are enabled.
- Keep the MVP narrow: Identity's framework tables can remain as-is. Defer external login, broad integration catalogs and in-app notifications until used. Make a published workflow version the canonical configuration. Keep independently managed lead rules only if product needs reusable rules across workflows, and snapshot the effective rules for execution. Keep billing periods and expiring grants as normalization, with the subscription's current period maintained as a projection and the ledger reconciled against grant and reservation state.

## Frontend and security verification

Ran the production frontend locally and used headless Chrome through DevTools at 1440px and 390px. The landing, public dashboard preview, Solutions, Workflows, Leads, Executions, Approvals, Integrations, Usage, Billing, Settings, Login, and Registration rendered without horizontal overflow at both widths. The test clicked the preview CTA and nine workspace links and expanded a sample execution. Login and registration were checked by direct route. Registration currently has no visible link from the public navigation. This is a discoverability gap to address when registration opens.

The landing showed sky-blue CTA classes, LeadOps as the first release in development, both subsequent solutions as coming soon, and an announcement instead of prices. The active page scan found no retired video/social messaging or offers of free or unlimited usage. The preview identified its data as demonstration data. Opening and interacting with it left cookies, local storage, and session storage empty. Workspace pages showed pending access, and the sign-in and registration views offered no credential submission. The source has no active payment UI or success flow.

The rebuilt API returned 200 for Health. Development Swagger contained only /Health. All legacy collection paths returned 404: Users, SubscriptionPlans, Projects, SocialAccounts, CreditTransactions, VideoJobs, GeneratedVideos and Payments. Sample leads, workflows, integrations, login and checkout paths also returned 404. Private records, credentials and payment or AI execution actions had no published API surface. This validates the current absence of exposure, while real tenant enforcement remains untested until real endpoints exist.

The backend build passed with zero build warnings or errors. The Next.js production build, standalone TypeScript check, and ESLint all passed. The runtime checks are smoke tests and do not verify a real-device viewport or a live database.

## Phase 6 readiness

No. The frontend and current API pass this validation, and the migrations are internally consistent offline. Applying and checking the full migration chain in VirixaAI_Validation is still an open prerequisite. Resolve the LocalDB blocker, inspect the applied SQL catalog, and agree the tenant/period integrity corrections before enabling financial or execution write paths. No LeadOps, authentication, Stripe, or AI implementation was started in this phase.

[Microsoft SQL Server Express LocalDB installation](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb)


## Live acceptance

The earlier sections record offline findings. The local acceptance gate now passes for starting Phase 6 development.

- The default MSSQLSERVER service on MedicashiftLT01 accepted Windows Integrated Authentication over the local connection. SQL Server reported version 17.0.1000.7, Standard Developer Edition (64-bit).
- Reviewed and applied the idempotent full forward SQL to VirixaAI_Validation. Applied history contains InitialCreate, BusinessAutomationFoundation and EnforceAutomationParentIntegrity. The new migration backfills version and billing-period scope using the original parent records, enforces composite foreign keys and adds three checks. The forward SQL replaced five weaker foreign keys and five indexes and did not drop tables or columns or delete rows. The first sqlcmd run failed at a filtered index with QUOTED_IDENTIFIER off. The reviewed script completed when rerun with sqlcmd -I.
- The catalog has 46 user tables, 53 foreign keys, 150 user-table indexes (101 unique and five filtered), five check constraints and six rowversion columns. Every foreign key and check constraint is enabled and trusted. DBCC CHECKDB completed successfully. The legacy catalog contains the three historical rows and AutomationPlans is empty.
- [Relational verification](verify-relational-integrity.sql) inserts valid fixture rows and asserts eight rejected writes, including cross-tenant references, same-tenant parent mismatches, duplicate execution keys and invalid billing or credit values. The transaction rolled back, and Organizations had zero remaining fixtures.
- The backend Release build passed with zero warnings and errors. Its development-only /Health/n8n endpoint returned ok via local n8n /healthz. All eight retired API routes returned 404. The prior browser smoke results apply to the unchanged frontend in this validation pass.
- SQL Server warned that long provider names and keys could exceed clustered key limits in AspNetUserLogins and AspNetUserTokens. Those provider flows are outside the current application surface. Bound those keys before enabling external Identity providers or persisted provider tokens.
- The gate covers local infrastructure and the relational foundation. Authenticated tenant isolation, paid entitlement and allowance enforcement, workflow execution, approvals, private n8n workflow dispatch and bounded AI still require Phase 6 implementation and end-to-end verification.


### Master prompt follow-up

A fresh frontend production build passed before Phase 6 changes. The live database has 377 columns, 46 primary keys and 32 unique constraints. All seven ASP.NET Core Identity tables are present. The five replacement foreign keys each have three columns, and the three preserved legacy monetary columns still use decimal(18,2).

The n8n readiness endpoint returned HTTP 200, and the unauthenticated workflow administration route returned 401. The local npm cache contains n8n 2.8.4 and the default n8n directory contains a SQLite database with its WAL. Backend connectivity was verified through the existing health probe. Webhook authentication configuration and workflow dispatch and execution tracking still need dedicated validation with an integration workflow.

n8n reported email authentication. The execution list returned 401 without a session, and a random unregistered webhook path returned 404. No saved workflow was invoked.
