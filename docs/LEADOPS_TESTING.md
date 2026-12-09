# LeadOps testing

The real SQL Server suites use VirixaAI_Validation. Run the commands in [Phase 6 validation](PHASE_6_VALIDATION.md#running-validation). The accounting executable covers transactional holds, cost and credit caps, partial settlement, ledger idempotency, cancellation, expiry and rollback. The PowerShell suite runs isolated API processes and removes its generated account, tenant and entitlement rows. It uses explicitly identified Development fixture entitlements.

Use [Phase 6 validation](PHASE_6_VALIDATION.md) for the executed tests and scenario status. The suites do not require external messaging, hosted infrastructure, or a paid AI provider.

The API suite includes concurrent HMAC delivery, changed-payload replay, contact deduplication, admission denial and rollback after a persisted workflow hold. The fixture temporarily disables one workflow step, restores it and retries the same event. It also exercises approval, rejection, cancellation and expiration.

Approved LeadOps finalization runs through the [SQL outbox worker](WORKFLOW_EXECUTION_ARCHITECTURE.md). Refresh the execution after approval to see its final status.

## Reusable UAT checks

See [the executable test scenarios](LEADOPS_TEST_SCENARIOS.md) and [local test environment specification](LEADOPS_TEST_ENVIRONMENT_SPECIFICATION.md). Existing SQL and API utilities remain available. Worker reliability checks are opt-in with -WorkerReliability.

