# AI cost management

Use separate workflow execution and AI budgets. Validate active subscription, organization permission, billing period and applicable quota on the server. Deterministic rules run first. Allow only approved provider-independent tasks, models and schema versions.

Estimate the upper bound before a call using maximum input/output tokens, allowed attempts and a versioned rate. Atomically reserve organization credits and organization/platform spending capacity. Serialize competing admissions against the same quota and grant rows, allocate by earliest eligible expiry, and reject insufficient available balance. Changes to counters, reservations, grants and audit/outbox records commit together.

Track provider request identifier, model, actual input/output/cache tokens, actual cost and currency, rate version and credits consumed. Settle once using a durable operation key, release unused reservations, and reconcile unknown provider outcomes before retry. A reservation expiry must not release an in-flight charge until its outcome is resolved. Alert on cap pressure and reconciliation delays. Use mocked providers for tests and keep paid calls disabled in development without approval.

## Phase 7 rule preview and usage

Workflow sample evaluation uses deterministic rules and neither invokes the development simulator nor admits an execution. A published test lead follows entitlement enforcement and real accounting. The usage screen shows available workflow units and AI credits as separate balances.
