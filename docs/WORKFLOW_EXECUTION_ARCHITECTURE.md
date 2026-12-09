# Workflow execution architecture

## Durable approval continuation

The approval API commits the human decision, audit entry, execution state and outbox message in one SQL Server transaction. The outbox operation key is unique per organization and approval. Repeated decisions return the recorded outcome. The worker picks up the queued operation from SQL Server after a restart.

Each database-only finalization runs in one transaction guarded by the organization application lock. The worker checks the candidate row version after locking and revalidates the active workflow, paid entitlement and approver membership. The execution, step, lead activity, audit and outbox acknowledgment commit together. An interruption rolls back the transaction and leaves the item eligible for polling. The worker uses the original published workflow version and the workflow allowance already settled by intake.

Transient errors schedule exponential backoff. Execution is marked RetryScheduled until its next attempt. After the configured maximum, the worker attempts to record Failed and close the outbox item. The current execution worker only performs local database changes. External execution will require a persisted claim and explicit reconciliation of uncertain provider outcomes.

| Configuration | Default |
|---|---:|
| LeadOps__WorkerEnabled | true |
| LeadOps__WorkerConcurrency | 2 |
| LeadOps__WorkerTimeoutSeconds | 20 |
| LeadOps__WorkerMaxAttempts | 4 |
| LeadOps__RetryBaseSeconds | 2 |

The worker configuration applies per API process. Workers select at most one ready candidate per organization in each poll. Customer-configured schedules, cross-process global worker limits, worker leases and private provider dispatch remain open.

## Durable manual and signed intake

Manual, signed webhook and signed website-form routes accept the Prefer: respond-async header. A single SQL transaction persists the selected version, queued execution, usage hold, and outbox work. The 202 response includes the persistent execution identifier and a detail Location. Existing callers continue receiving a synchronous result by default. A worker finalizes qualification, assignment, approval suspension if required, and usage settlement under the tenant transaction. Delayed work revalidates the paid period and reservation. Duplicate contact detection releases competing holds. Completed work clears the queued lead payload from the outbox.

The execution detail response includes scoped usage, sanitized errors and approval retry history. The approval decision remains recorded when an operator cancels queued continuation.

