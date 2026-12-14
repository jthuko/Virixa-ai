# Phase 6 completion and local UAT handoff

The application runs at http://localhost:3000/login. The managed API runs at http://localhost:5000 and the private n8n 2.8.4 listener at http://127.0.0.1:5678. All nine Identity accounts and six UAT organizations were verified in localhost/VirixaAI_Validation. Benchmark tenants use separate allowances. Seeded and acceptance-test executions appear in the database and authenticated workspace.

## Milestone results

| Milestone | Status | Evidence |
| --- | --- | --- |
| A. Reusable UAT environment | PASS | SQL and authenticated admission checks verified the tenant fixtures, owner credentials, persisted usage and leads, and five supported demonstration workflows. The reset preview passed. Destructive reset and password rotation were not exercised. |
| B. Local startup | PASS | Launcher resolved backend and frontend configuration, checked migration state, managed the existing processes, and checked n8n readiness. |
| C. Approval reliability | PASS | SQL-driven transient and permanent failure, real timeout, backoff and max attempts, cancellation, restart, duplicate work prevention, approver revocation and entitlement expiration. |
| D. Durable workflow execution | PASS | Manual and both signed routes opt into durable intake. Scheduled execution, approval continuation, replay, cancellation and reservation settlement use persisted execution state. |
| E. Leases and recovery | PASS | A killed worker's lease was recovered while two replacement workers competed. SQL verified one admitted lead, one completion attempt and one workflow charge. |
| F. Schedules | PASS | Time-zone-aware create and update, policy choices, duplicate rejection, one missed occurrence recovered and deactivation verified. One execution and charge were observed across two scheduler instances. Four daylight-saving and boundary assertions passed. |
| G. Traffic management | PASS | Global and organization lease limits, SQL queue capacity, tenant intake limits and bounded admission are implemented. The corrected load test observed controlled 503 backpressure at 100 concurrent submissions and zero HTTP 500 responses. |
| H. Private n8n | PASS | Live pinned n8n completed one approval-gated dispatch, authenticated its callback, denied a stale callback, and acknowledged retry without duplicating the receipt or charge. Production licensing and deployment remain open. |
| I. Bounded AI | PASS | Development simulator only. Verified deterministic zero-AI, scoped simulated credits, extraction and summary, no protected assignment from untrusted input, idempotent replay and exhausted-allowance fallback. SQL accounting regression covers cap and reservation invariants. |
| J. Authenticated workspace | PASS | Overview, leads, workflow rule editor, schedules, approvals, integrations, usage, billing status, membership and settings use scoped APIs. Chrome smoke journeys passed at 1440 and 390 pixels. |
| K. Verification scripts | PASS | The required scripts and reusable equivalent cases are listed in LeadOps test scenarios. |
| L. Load validation | PASS | Executed 10, 50 and 100 concurrent requests. The accepted counts were 10, 50 and 52. All accepted executions finished without duplicate execution or charging. |
| M. Business value validation | PASS | Measured 112 synthetic leads in the corrected deterministic benchmark. Separate tests exercised ambiguous inquiry handling and human approval. |

## Source and migration

- Development provisioning and test credentials use the [UAT command](../backend/Development/LeadOpsTestEnvironment.cs) and [local scripts](../scripts/).
- The [LeadOps API](../backend/Controllers/OrganizationsController.LeadOps.cs), [schedule API](../backend/Controllers/OrganizationsController.Schedules.cs), [approval worker](../backend/Usage/LeadOpsApprovalWork.cs), [private orchestration](../backend/Usage/LeadOpsOrchestration.cs), and [development AI simulator](../backend/Usage/LeadOpsAiSimulator.cs) handle admission and processing.
- The [LeadOps workspace](../frontend/components/leadops-workspace.tsx) and [organization workspace](../frontend/components/organization-workspace.tsx) render authenticated data.
- The [LeaseOwnerId migration](../backend/Migrations/20261208224837_AddWorkflowQueueLeaseOwner.cs) adds one nullable column. Generated SQL was reviewed and applied only to the isolated validation catalog. Earlier migration files were preserved.
- Detailed test outcomes are in [Phase 6 validation](PHASE_6_VALIDATION.md) and [business value validation](LEADOPS_BUSINESS_VALUE_VALIDATION.md).

## Start and sign in

```powershell
./scripts/Start-LeadOpsN8nUat.ps1
./scripts/Start-LeadOpsTestEnvironment.ps1 -InitializeFixtures
./scripts/Test-LeadOpsEnvironment.ps1
```

Go to http://localhost:3000/login and sign in as owner@virixa.test. Retrieve the protected credential on the same Windows account using [the account guide](LEADOPS_TEST_ACCOUNTS.md). To provision separately, use `./scripts/Initialize-LeadOpsTestEnvironment.ps1`. Use `-RestartApi` on the launcher to reload a changed local API build.

## Manual acceptance checklist

1. Select Summit Business Solutions. Check the real organization overview and simulated entitlement on Billing and Usage.
2. Open Workflows and select a published configuration. Inspect editable qualification and assignment rules. Submit one new deterministic lead and replay its operation key to confirm one execution.
3. Submit a lead through the approval workflow, decide the pending approval, inspect the resulting execution, and confirm the original workflow version and usage balance.
4. Create a schedule in the organization's time zone, inspect its next occurrence and history, then deactivate it.
5. Run the bounded simulator and n8n integration checks using the supplied PowerShell scripts. Check that execution usage and correlation are visible without credentials.
6. Sign in as an external test account and confirm Summit is absent. Run the reusable admission and tenant regression.
7. Repeat the principal workspace steps in desktop and mobile browser widths.

Production capacity, commercial n8n licensing and any production AI provider remain outside this local handoff.

## Final automated regression

Release and frontend production builds, TypeScript, ESLint and EF snapshot verification passed. The directly counted suites passed 20 accounting assertions, eight relational rejection cases, and four daylight-saving and scheduling assertions. The combined API regression passed with -WorkerReliability -PlatformDailyWorkflowLimit 1200. Its test fixture used the same isolated catalog as the benchmark, so the platform ceiling was set above the earlier benchmark consumption. Live traffic controls verified 429, 503, Retry-After, and cancellation without charge. The expanded browser smoke run checked overview, workflows, leads, executions, approvals, usage, schedules, integrations, billing and settings at both viewport sizes.

The reset operation was verified in preview mode. Password rotation and destructive reset were not executed. The n8n success and replay paths were tested against the real local executor. A simulated network outage with a late n8n callback was not exercised. Commercial licensing remains open.
