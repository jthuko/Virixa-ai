# Phase 6 validation

## Phase 6.3 admission and reservations

The reviewed migration 20261204040109_AddUsageReservationLifecycle applied in VirixaAI_Validation. SQL Server reported enabled and trusted amount, expiry and consumption constraints. The filtered unique index allows one workflow hold per execution. EF Core reported no pending model changes.

| Criterion | Result | Evidence |
|---|---|---|
| Unpaid and expired admission | PASS | Direct authenticated POST returned 402 with no active paid period and after the fixture billing window ended. |
| Direct cross-tenant admission | PASS | The same POST returned 404 for an authenticated outsider. |
| Workflow allowance and concurrency | PASS | Two authenticated requests raced for one remaining execution. One succeeded and one returned 409. Further requests could not consume the exhausted allowance. |
| Duplicate charging | PASS | Same-key replay returned the original execution. A changed payload returned 409. SQL contained one settled execution and one workflow reservation. |
| Organization and platform caps | PASS | SQL integration assertions exercised allowance, platform workflow capacity, credit availability and outstanding cost holds. |
| Rollback and nonnegative balances | PASS | SQL Server rejected a negative grant update and rollback removed the fixture holds and ledger entries. |
| Tenant and period integrity | PASS | The accounting suite rejected a foreign execution and another period. The relational suite also verified the composite foreign keys and eight invalid writes. |
| Settlement and uncertainty | PASS | Partial settlement deducted five credits once from a seven-credit hold. Known cancellation and unstarted expiration released holds. Expiry moved an in-flight hold to Uncertain and retained its credits until settlement. |
| Rejected requests and external work | PASS | The admitted and rejected deterministic requests used no configured executor or AI provider. The API suite verified zero AI usage rows and zero outbound messages for the fixture. |
| Webhook and website-form admission | PASS | Both routes passed live signed intake and settlement validation below. |
| Scheduled and background dispatch | NOT IMPLEMENTED | Scheduled or asynchronous workflow admission and provider dispatch are later milestones. The current background worker only expires or retains existing holds. |

The validation fixture is accepted only in Development, with LeadOps__EnableValidationEntitlements enabled, and against the exact VirixaAI_Validation database. The API test removes the generated tenant, payment, plan and usage rows. The credit accounting test uses rollback-only data and invokes no providers.

## Running validation

Run from the repository root. The SQL database must already have the reviewed migrations.

```powershell
dotnet restore tests/UsageAccounting.SqlServer --ignore-failed-sources -p:NuGetAudit=false
dotnet run --project tests/UsageAccounting.SqlServer -c Release --no-restore
.\docs\verify-auth-and-tenancy.ps1
sqlcmd -S localhost -E -C -I -b -d VirixaAI_Validation -i docs/verify-relational-integrity.sql
dotnet ef migrations has-pending-model-changes --project backend --configuration Release --no-build
```

The accounting suite executed 20 assertions. The relational suite executed the valid-write fixture and eight negative cases. The live API suite exercised authentication, tenant membership, paid entitlement, competition for the last allowance, idempotency and SQL side-effect checks.

## Runtime configuration

Set Usage__PlatformDailyWorkflowLimit to an explicitly allocated positive daily cap. Workflow admission fails closed if the cap is absent or exhausted. Cost holds require positive Usage__OrganizationDailyAiCostUsd and Usage__PlatformDailyAiCostUsd. These are operational caps in USD and do not seed or change subscription prices.

The lifecycle retains all reservations and records transitions with the workflow correlation ID. A periodic worker releases expired unstarted reservations and marks expired in-flight reservations Uncertain. An uncertain reservation keeps its allowance until an explicit known-outcome reconciliation. The AI provider and n8n dispatcher are later milestones and do not run in the accounting suites. No cloud or AI API charges were incurred.

## Signed intake and approval regression

The live Windows-authenticated suite exited successfully against VirixaAI_Validation. It admitted one manual lead and two signed leads with three settled workflow units before the approval scenarios. The signed routes rejected missing and invalid signatures, a mismatched workflow scope, a stale timestamp, malformed JSON, a changed replay payload, an expired entitlement and an exhausted allowance. Concurrent identical signed deliveries shared one execution. A normalized contact duplicate across intake sources returned the original lead without creating another execution.

The suite temporarily changed the fixture qualification step to force a failure after the workflow hold was persisted. Restoring the step and retrying the same event succeeded. SQL verified the expected lead, execution and reservation counts, lead activities and intake audit receipts. The API confirmed that both signed leads matched the configured qualification rule, were assigned to the configured account, and were inaccessible to an authenticated outsider.

The suite checked four approval outcomes: rejection, approval, cancellation and expiration. It also verified repeated decisions and cross-tenant denial. An initial run exposed a 500 on repeated decisions because the shared EF query disabled tracking for approval records. The corrected suite passed. Backend Release build, frontend production build with TypeScript checking, ESLint and EF model snapshot verification also passed in this run.

The local n8n readiness request could not connect to port 5678. Executor dispatch, callbacks, scheduled execution, bounded AI and the full browser acceptance journey still require implementation or verification.

## Durable approval continuation

The Release build and the live API regression passed against VirixaAI_Validation. The suite disabled the worker, accepted an approval and observed its persisted Queued execution. It restarted the API with the worker enabled and observed successful finalization against the original workflow version. The signed intake, rejection, pending cancellation, expiry, repeated decision, authentication and tenant checks also passed. The current test covers process restart before finalization. Worker interruption during a transaction, concurrent worker contention, backoff exhaustion and load benchmarks are pending.

## December 8 local UAT and durable intake

The Release build succeeded with zero warnings and errors. The launcher started the application at http://localhost:3000/login and API at http://localhost:5000. The n8n health probe reported unavailable. SQL confirmed all six named organizations and nine Identity accounts. The live acceptance gate authenticated the Summit owner, checked all scoped fixture counts and balances, rejected cross-tenant access, rejected unpaid and expired admission, rejected admission at exhausted workflow allowance, and ran deterministic intake with zero AI allowance. The fixture repair preserved five earlier successful executions and published a corrected approval workflow version. The fresh acceptance gate observed five active approvals with one workflow unit per submitted lead.

The existing API regression plus the opt-in live worker suite passed transient and permanent failures, restart during retry, a 3-second and 6-second backoff, maximum attempts, cancellation during retry, approver revocation, and entitlement expiration. The three-route queued intake test passed manual, webhook and website execution and same-key replay, with three total workflow charges and zero AI credits used.


## December 9 queue, schedule, simulator and n8n verification

The additive migration 20261208224837_AddWorkflowQueueLeaseOwner added one nullable uniqueidentifier column to OutboxMessages. The generated SQL was reviewed before application to VirixaAI_Validation. EF reported no pending model changes after application. With the lease-backed worker, the existing API suite and expanded approval reliability scenarios passed again.

Live schedule validation confirmed an America/Chicago next occurrence, duplicate definition rejection, one missed occurrence recovered and executed, cross-tenant denial, one workflow charge and deactivation. Actual desktop and mobile Chrome sessions verified the existing authenticated workflows, leads, executions, approvals, usage and sign-out journeys at 1440 and 390 pixels.

The bounded simulator regression verified zero AI usage for deterministic leads, a 134-credit simulated result for an ambiguous inquiry, repeat delivery with the same execution, no AI usage when allowance was exhausted, and no automated assignment based on the untrusted instruction. The actual n8n 2.8.4 process used a dedicated loopback profile. Live validation verified human approval before dispatch, header authentication, scoped callback authentication, stale callback denial, duplicate callback acknowledgement with one SQL receipt, and one workflow charge.

## December 10 final regression

- Backend Release build passed with zero warnings and zero errors. Frontend production build, standalone TypeScript and ESLint passed.
- EF reported no pending model changes. SQL relational verification passed its valid-write fixture and eight rejection cases, then rolled back. All 20 SQL accounting assertions and all four daily scheduling assertions passed.
- The combined authentication, tenancy, signed intake, approval, restart and reliability regression passed against the latest Release assembly. An earlier run with the regression's default platform cap returned 409 because the existing benchmark had already consumed that cap. The shared isolated catalog run used an explicit -PlatformDailyWorkflowLimit 1200 to leave quota for the new fixture. The tenant's last-unit race and the accounting suite's platform-cap assertion remained active.
- Two competing workers recovered a killed worker's lease with one lead and one charge. Two scheduler instances produced one occurrence. A real SQL app lock triggered the configured worker timeout, and retry completed the original approved execution.
- The low-capacity test returned 503 with Retry-After for queue saturation and 429 for the organization intake limit. Cancelling a queued execution released its hold without charge.
- All three durable intake routes passed execution and replay. Structured service extraction, summary, approval-gated live n8n processing, and authenticated Chrome navigation passed. The same managed stack responded at http://localhost:3000/login and http://localhost:5000/Health after the regression.
- The final SQL check observed 87 Summit leads after smoke testing, five demonstration workflows and five actionable pending approvals. The reset preview identified six fixture organizations. Destructive reset and password rotation were not run.
- The local 10, 50 and 100 concurrent request measurements are in [business value validation](LEADOPS_BUSINESS_VALUE_VALIDATION.md).
The final managed API assembly matched the verified Release assembly by SHA-256. The frontend sign-in page, API health endpoint and n8n readiness endpoint each returned HTTP 200. The n8n webhook rejected unauthenticated dispatch with HTTP 403.
