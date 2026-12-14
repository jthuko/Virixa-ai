# LeadOps test scenarios

| Case | Verification |
| --- | --- |
| Authentication, tenant isolation, allowance contention, signatures, rollback, replay and approval restart | Run the combined API regression in verify-auth-and-tenancy.ps1 against an isolated Release build. |
| Approval backoff, retry cancellation, entitlement expiration and revoked approver | Run the API regression with -WorkerReliability. The regression must be the only active worker against its SQL fixture catalog. |
| Persistent six-tenant UAT and paid admission | Run scripts/Test-LeadOpsEnvironment.ps1 against the started UAT stack. |
| Manual, webhook and website asynchronous admission and same-key replay | Run scripts/Test-LeadOpsQueuedIntake.ps1. It creates three Summit leads and verifies exactly three workflow charges with no AI credit consumption. |
| Relational integrity and SQL accounting | Run verify-relational-integrity.sql and the UsageAccounting.SqlServer project against VirixaAI_Validation. |
| Authenticated visual smoke | Run scripts/Test-LeadOpsBrowser.ps1 with the UAT stack running and Chrome installed. |


## Verification script equivalents

| Requested check | Reusable implementation |
| --- | --- |
| Submit-TestLead, Submit-SignedTestLead | PowerShell scripts of the requested names. Both support asynchronous submission. |
| Test-DuplicateLead, Test-InvalidWebhookSignature | The combined API regression covers same-key replay, contact deduplication, changed payload and invalid signatures. |
| Test-WorkflowAdmission, Test-TenantIsolation | The persistent environment check and combined API regression cover admission and tenant scope. |
| Test-ApprovalFlow | The combined API regression and its -WorkerReliability cases exercise all approval outcomes and continuations. |
| Test-UsageReservations | The UsageAccounting.SqlServer project runs 20 SQL assertions. The existing relational and API suites cover parent relationships, accounting and side effects. |
| Test-AmbiguousLead, Test-N8nIntegration | PowerShell scripts of the requested names against the managed UAT stack. |
| Scheduled executions and worker claims | Test-LeadOpsSchedules.ps1 and Test-LeadOpsWorkerLease.ps1. |

When the shared local catalog already contains the load benchmark, pass `-PlatformDailyWorkflowLimit 1200` to the combined API regression. Use `./scripts/Test-LeadOpsTrafficLimits.ps1` to verify rate limiting, queue backpressure, Retry-After and release on cancellation. It temporarily restarts only the managed UAT API.
