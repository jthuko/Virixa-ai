# Architecture

Use a modular ASP.NET Core monolith with Identity, Organizations, Billing, Workflows, Integrations, Approvals, AI, Usage, Audit and Notifications. LeadOps is a vertical product module. Use the existing React/Next.js stack for guided configuration and monitoring, SQL Server for durable state and EF Core for persistence.

The API owns tenant identity, membership, authorization, billing entitlements, counters, configuration, rules, approvals and cost reconciliation. n8n runs privately as an internal integration executor. Dispatch via an outbox after committing authorization, usage state and an execution record. Use narrowly scoped service credentials and versioned commands. Validate callbacks and make them idempotent. External actions require a current scoped grant and any recorded approval. Commercial deployment requires prior verification of n8n licensing for the intended arrangement.

## Execution lifecycle

1. Authenticate and validate the input source, resolve its organization, and deduplicate by a durable source key.
2. Under a transaction, validate paid period and workflow allowance, create or return the idempotent execution, bind a published immutable version, and persist the workflow usage and dispatch record.
3. Evaluate deterministic rules and record decisions. If AI is necessary, reserve applicable usage, call an approved bounded model outside the transaction, and validate the output schema.
4. Pause at approval where configured. Resume once using a recorded decision and recheck permission and entitlement before the external effect.
5. Execute authorized actions, persist outcomes and attempts, reconcile usage and cost, and record correlated audit history.

Use bounded retries, leases, backoff, timeout recovery and stable operation IDs. Reconcile an unknown external outcome before retrying an action. Treat deployment, commercial licensing, provider integrations and tenant runtime enforcement as explicit milestones.

Approved LeadOps finalization runs through the [SQL outbox worker](WORKFLOW_EXECUTION_ARCHITECTURE.md). Refresh the execution after approval to see its final status.

## Phase 7 organization workflows

Scoped workflow drafts and onboarding progress use the existing SQL audit trail. Explicit publication still creates immutable workflow versions. Sample evaluation calls the deterministic qualification and assignment engine without admitting executable work. In-app notifications reuse organization membership and are written within the lead processing transaction. [Recovery behavior](OPERATIONAL_RECOVERY.md).
