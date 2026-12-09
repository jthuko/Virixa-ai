# VIRIXA AI — PHASE 6 CONTINUATION AND COMPLETION

## 1. Objective

Continue the existing LeadOps implementation until the complete MVP is ready for local user acceptance testing.

Do not restart completed phases.

Repository:

C:\Users\John\Documents\GitHub\Virixa-ai

Read:

- AGENTS.md
- docs/PHASE_6_MASTER_IMPLEMENTATION.md
- docs/PHASE_6_VALIDATION.md
- docs/IMPLEMENTATION_STATUS.md
- docs/WORKFLOW_EXECUTION_ARCHITECTURE.md
- docs/LEADOPS_USER_ACCEPTANCE_GUIDE.md
- docs/ARCHITECTURE.md
- docs/SECURITY.md
- docs/AI_COST_MANAGEMENT.md

The previously referenced PHASE_6_COMPLETION_AND_UAT_MASTER.md was absent from the checkout.

Do not treat its absence as a blocker.

This prompt contains the remaining implementation and UAT requirements. Preserve the original 22-section master document.

Save this prompt as:

docs/PHASE_6_REMAINING_IMPLEMENTATION.md

## 2. Preserve Validated Functionality

The latest implementation report confirms:

- Authentication and authorization.
- Tenant isolation.
- Paid entitlement enforcement.
- Usage reservations.
- Manual deterministic LeadOps.
- Signed webhook intake.
- Website form intake.
- Human approval API.
- Durable approval continuation.
- Approval continuation after application restart.
- SQL accounting integrity.
- Twenty accounting assertions.
- Backend Release build with zero warnings and errors.

Worker timeouts and bounded exponential retries are implemented but require live verification.

Preserve these components.

Do not unnecessarily rewrite existing working functionality.

## 3. Resolve Stale Local API

The existing API on port 5000 is running an older build.

Identify the process and verify that it belongs to Virixa AI.

Provide a controlled procedure to stop and restart the outdated application instance.

Do not terminate unrelated processes.

Do not interrupt an active development session without authorization.

Verify that the restarted API is running the latest implementation.

Record:

- Process identifier.
- Application version or build identifier.
- Backend URL.
- Health status.
- Target database.
- Background worker availability.

Use an isolated test instance when necessary.

## 4. Validate Existing Worker Reliability

Before extending the worker architecture, validate the existing timeout and retry functionality against live SQL Server.

Test:

- Transient execution failure.
- Permanent execution failure.
- Worker timeout.
- Exponential retry backoff.
- Maximum retry limit.
- Application restart during retry delay.
- Cancellation during retry.
- Duplicate queued work.
- Repeated approval decisions.
- Approval continuation after restart.
- Subscription expiration before continuation.
- Approver permission revocation before continuation.

Verify that previously settled workflow allowances are not charged again.

Verify that the original published workflow version is preserved.

Persist failure information and retry history.

Do not proceed until mandatory worker reliability tests pass.

## 5. General Durable Background Execution

Extend the existing SQL Server queue beyond approval continuation.

Support durable execution for:

- Manual lead intake.
- Signed webhook intake.
- Website form intake.
- Scheduled workflows.
- Approval continuation.
- Retry processing.
- n8n dispatch.
- AI-dependent processing.

Preserve existing synchronous behavior where required for compatibility.

For asynchronous admission, atomically persist the execution, allowance reservation and queued work.

Return a persistent execution identifier and retrievable status.

Reuse existing outbox and workflow execution entities.

Implement incremental database migrations only where necessary.

Do not rewrite historical migrations.

## 6. Worker Leases and Concurrency

Implement safe multi-worker execution.

Support:

- Atomic queue claiming.
- Worker identifiers.
- Lease ownership.
- Lease expiration.
- Lease renewal.
- Execution heartbeats where appropriate.
- Recovery of abandoned work.
- Configurable global worker concurrency.
- Configurable per-organization concurrency.
- Protection against stale workers completing reclaimed work.
- Idempotent step execution.

Use SQL Server concurrency controls.

Do not introduce Redis, RabbitMQ or additional infrastructure.

Validate with multiple worker instances.

Ensure concurrent workers cannot duplicate execution results, protected actions or charges.

For external actions, use provider-supported idempotency and reconciliation rather than claiming guaranteed exactly-once delivery.

## 7. Scheduled Workflow Execution

Implement durable scheduled workflow triggers.

Support:

- Configurable schedules.
- Explicit time zones.
- Next execution time.
- Schedule activation and deactivation.
- Missed execution handling.
- Duplicate schedule prevention.
- Execution history.
- Entitlement checks.
- Usage reservation.
- Tenant isolation.

Document the policy for missed schedules, overlapping executions and daylight-saving transitions.

Scheduled workflows must use the same admission and accounting controls as other workflows.

Test scheduling across application restarts.

Do not allow a schedule to bypass paid subscription enforcement.

## 8. Peak Traffic Management

Implement initial traffic management using the existing ASP.NET Core and SQL Server infrastructure.

Support:

- Configurable global concurrency limits.
- Per-organization concurrency limits.
- Per-organization intake rate limits.
- Queue depth monitoring.
- Queue waiting time monitoring.
- Fair scheduling across organizations.
- Backpressure.
- Controlled retry behavior.
- Protection against one tenant monopolizing worker capacity.

Reject or defer requests safely when capacity is exhausted.

Do not accept work that cannot be durably persisted.

Do not bypass entitlement checks under load.

Make limits configurable rather than hardcoding production capacity assumptions.

## 9. Private n8n Integration

Reuse the existing local n8n environment.

Node.js: v22.23.5

npm: 10.9.9

Target n8n version: 2.8.4

Startup:

npx --yes n8n@2.8.4

Health endpoint:

http://localhost:5678/healthz

Verify availability and compatibility before live integration testing.

Implement:

- Replaceable orchestration provider abstraction.
- Authenticated private dispatch.
- Execution correlation identifiers.
- Authenticated callbacks.
- Callback replay protection.
- Callback idempotency.
- Timeout handling.
- Retry handling.
- Execution status synchronization.
- Safe recovery from uncertain external outcomes.

Create a dedicated LeadOps demonstration workflow.

Save a sanitized n8n workflow export in the repository.

Do not modify unrelated n8n workflows.

Do not send real external communications.

The ASP.NET Core backend remains authoritative for:

- Authentication.
- Tenant isolation.
- Entitlements.
- Usage reservations.
- Business rules.
- Human approvals.
- AI spending limits.
- Audit records.

n8n must not directly modify billing records or bypass backend authorization.

If n8n is unavailable, continue independent implementation and stub-based tests.

Mark actual n8n integration validation as BLOCKED until live verification passes.

Commercial n8n licensing remains unresolved.

## 10. Bounded AI Integration

Implement provider-independent AI processing using a development-only stub provider.

Always attempt deterministic processing first.

Use AI only when necessary for:

- Ambiguous lead classification.
- Structured information extraction.
- Inquiry summarization.

Implement:

- Strict structured output validation.
- Input validation.
- Maximum token limits.
- Maximum retry limits.
- Cost estimation.
- Atomic AI usage reservations.
- Organization spending caps.
- Platform spending caps.
- Usage reconciliation.
- Prompt injection protection.
- Safe fallback behavior.
- AI usage auditing.

Verify:

- Deterministic leads consume zero AI credits.
- Ambiguous leads invoke the stub only when necessary.
- Insufficient AI allowance prevents unauthorized invocation.
- Invalid AI responses are handled safely.
- Concurrent requests cannot exceed allowances.
- AI cannot authorize sensitive actions.
- Failed requests are reconciled correctly.
- Unknown consumption is not automatically treated as zero.

Clearly distinguish simulated AI usage from actual provider costs.

Do not make paid AI API calls.

## 11. Complete Authenticated LeadOps Workspace

Connect all remaining workspace functionality to actual backend services.

Preserve existing sky-blue branding.

Complete:

- Dashboard.
- Lead listing.
- Lead details.
- Lead search and filtering.
- Lead activity history.
- Qualification rules.
- Assignment rules.
- Workflow configuration.
- Scheduled workflows.
- Workflow execution history.
- Execution details.
- Pending approvals.
- Approval history.
- Integration configuration.
- Usage reporting.
- Billing status.
- Organization settings.
- Membership management.

Display actual persisted organization-scoped data.

Execution details must explain:

- Workflow version.
- Trigger source.
- Execution status.
- Queue waiting time where available.
- Rules evaluated.
- Rules matched.
- Qualification score.
- Assignment decision.
- Whether AI was required.
- Why AI was required.
- Usage consumed.
- Approval decisions.
- Retry history.
- Errors.

Do not fabricate dashboard metrics.

Include loading, empty, success and error states.

Validate desktop and mobile layouts.

## 12. Reusable User Acceptance Environment

The current manual registration process with a one-hour validation entitlement is not sufficient for ongoing product testing.

Implement a reusable local provisioning utility using actual application services.

Create:

scripts/Initialize-LeadOpsTestEnvironment.ps1

scripts/Test-LeadOpsEnvironment.ps1

scripts/Reset-LeadOpsTestEnvironment.ps1

scripts/Start-LeadOpsTestEnvironment.ps1

The provisioning utility must be:

- Development-only.
- Idempotent.
- Restricted to an approved isolated local database.
- Compatible with actual ASP.NET Core Identity.
- Compatible with actual subscription enforcement.
- Compatible with actual usage accounting.
- Safe to rerun without resetting existing passwords or allowances.

Require explicit test provisioning configuration.

Refuse to operate against production infrastructure.

Use VirixaAI_Validation or an explicitly approved isolated local UAT database.

Do not delete or truncate shared tables.

## 13. Test Organizations

Create six isolated test organizations.

### Summit Business Solutions

Primary simulated paying customer.

Configuration:

- Active test-only entitlement.
- Current billing period.
- 1,000 workflow execution allowances.
- 100,000 simulated AI tokens or equivalent existing credit units.
- $10 simulated AI spending cap.
- Approximately 50 synthetic leads.
- Five demonstration workflows.
- Approximately five pending approvals.
- Local n8n integration when available.
- Stub AI provider.

Use a documented reusable test billing period rather than requiring manual entitlement renewal every hour.

These are testing allowances, not production pricing.

### Unpaid Business

No active paid entitlement.

Zero workflow and AI allowances.

### External Business

Independent paid test organization for cross-tenant security testing.

### Exhausted Allowance Business

Active test subscription with zero remaining workflow allowance.

### Expired Subscription Business

Expired subscription with historical billing and usage records.

### AI Allowance Exhausted Business

Available workflow allowance but zero remaining AI allowance.

Verify that permitted deterministic workflows remain available.

## 14. Test Accounts

Create nine test accounts using ASP.NET Core Identity.

Primary organization:

- owner@virixa.test
- admin@virixa.test
- sales@virixa.test
- approver@virixa.test

Additional organizations:

- unpaid@virixa.test
- external@virixa.test
- exhausted@virixa.test
- expired@virixa.test
- aiexhausted@virixa.test

Use existing organization roles and permissions.

Do not introduce unnecessary global roles.

Generate secure local passwords.

Store credentials outside source control in a protected local file.

Provide secure credential retrieval instructions.

Do not print passwords in the final implementation report.

Provide explicit password rotation functionality.

## 15. Demonstration Business Data

Create realistic synthetic leads using fictional businesses and reserved test email domains.

Include:

- High-priority leads.
- Medium-priority leads.
- Low-priority leads.
- Qualified leads.
- Unqualified leads.
- Assigned leads.
- Unassigned leads.
- Ambiguous leads.
- Leads requiring approval.
- Duplicate submissions.
- Incomplete inquiries.

Configure editable qualification and assignment rules.

Include realistic budgets, urgency, service categories, geographic regions and lead sources.

Generate execution history through actual application services where practical.

Clearly distinguish seeded fixtures from runtime-generated records.

Do not fabricate successful execution history to conceal missing functionality.

## 16. Demonstration Workflows

Create five usable workflows:

1. Standard deterministic lead qualification.
2. Signed website and webhook intake.
3. AI-assisted lead qualification.
4. Human approval workflow.
5. Private n8n orchestration.

Include scheduled execution scenarios where supported.

All workflows must use actual admission, entitlement, reservation, execution and audit services.

Mark incomplete workflows as BLOCKED rather than simulating implementation success.

Do not send real external communications.

## 17. Testing Scripts

Create reusable PowerShell scripts:

scripts/Submit-TestLead.ps1

scripts/Submit-SignedTestLead.ps1

scripts/Test-DuplicateLead.ps1

scripts/Test-InvalidWebhookSignature.ps1

scripts/Test-AmbiguousLead.ps1

scripts/Test-WorkflowAdmission.ps1

scripts/Test-TenantIsolation.ps1

scripts/Test-ApprovalFlow.ps1

scripts/Test-N8nIntegration.ps1

scripts/Test-UsageReservations.ps1

Discover actual API contracts and authentication requirements.

Do not invent endpoints.

Use the actual signature algorithm and request format.

Keep secrets outside source control.

Return meaningful results and appropriate exit codes.

## 18. Safe Reset Utility

The reset utility must:

- Verify the local environment.
- Verify the target database.
- Identify test-owned records.
- Support dry-run mode.
- Display affected organizations.
- Require explicit confirmation.
- Preserve unrelated records.
- Preserve migrations.
- Preserve unrelated n8n workflows.

Do not drop the database.

Do not truncate application tables.

Do not automatically reset test data during startup.

## 19. Local Load Testing

Run isolated synthetic load tests after durable execution and worker concurrency are validated.

Progressively test:

- 10 concurrent submissions.
- 50 concurrent submissions.
- 100 concurrent submissions.

Use separate benchmark fixtures and allowances.

Measure:

- Accepted requests.
- Rejected requests.
- Completed executions.
- Failed executions.
- Duplicate executions.
- Duplicate charges.
- Queue depth.
- Queue waiting time.
- Execution duration.
- Throughput.
- CPU consumption where available.
- Memory consumption where available.

Test multiple organizations concurrently.

Verify queue fairness and tenant isolation under load.

Do not treat local results as production capacity guarantees.

## 20. End-to-End Acceptance

Run actual authenticated browser and API tests.

Validate:

- Registration and login.
- Organization management.
- Paid entitlement.
- Manual lead intake.
- Signed webhook intake.
- Website form intake.
- Deterministic qualification.
- Assignment.
- Durable background execution.
- Scheduled execution.
- Approval suspension.
- Approval continuation.
- Approval rejection.
- Approval expiration.
- Application restart recovery.
- Worker lease recovery.
- n8n dispatch and callbacks.
- Bounded AI processing.
- Usage reconciliation.
- Duplicate prevention.
- Unpaid organization restrictions.
- Expired subscription restrictions.
- Exhausted allowance restrictions.
- Cross-tenant access rejection.
- Dashboard accuracy.
- Responsive frontend behavior.

Use actual SQL Server persistence.

Verify that all protected actions and usage charges remain consistent during failures and retries.

Run complete backend and frontend regression suites.

Report actual test counts and skipped tests.

## 21. Business Value Benchmark

Create a reproducible demonstration using synthetic lead submissions.

Measure:

- Unique leads processed.
- Duplicate submissions prevented.
- Successful executions.
- Failed executions.
- Percentage processed without AI.
- Percentage requiring AI.
- Simulated AI costs.
- Average execution time.
- Manual review requirements.
- Approval outcomes.
- Assignment accuracy against configured rules.

Clearly distinguish measured results from estimated business benefits.

Do not invent customer savings or production performance figures.

## 22. Documentation

Update:

- docs/PHASE_6_VALIDATION.md
- docs/IMPLEMENTATION_STATUS.md
- docs/WORKFLOW_EXECUTION_ARCHITECTURE.md
- docs/ARCHITECTURE.md
- docs/LEADOPS_IMPLEMENTATION.md
- docs/LEADOPS_TESTING.md
- docs/LEADOPS_USER_ACCEPTANCE_GUIDE.md
- docs/LOCAL_DEVELOPMENT.md
- docs/N8N_INTEGRATION.md

Create or update:

- docs/TRAFFIC_AND_SCALABILITY.md
- docs/LEADOPS_TEST_ENVIRONMENT_SPECIFICATION.md
- docs/LEADOPS_TEST_ACCOUNTS.md
- docs/LEADOPS_TEST_SCENARIOS.md
- docs/LEADOPS_BUSINESS_VALUE_VALIDATION.md
- docs/PHASE_6_COMPLETION_REPORT.md

Document exact verified startup commands and URLs.

Ensure future development sessions can resume from repository documentation without relying on previous conversations.

## 23. Final User Acceptance Handoff

Provide the exact commands required to:

1. Start or verify n8n.
2. Start the latest backend build.
3. Start the frontend.
4. Initialize the test environment.
5. Verify the test environment.
6. Retrieve local test credentials.
7. Log in as owner@virixa.test.
8. Test each demonstration workflow.
9. Test human approvals.
10. Test AI-dependent leads.
11. Test subscription restrictions.
12. Test tenant isolation.
13. Safely reset test data when requested.

The product owner must not need to manually create a new organization and grant a one-hour entitlement every time testing begins.

Provide a permanent reusable local testing utility.

## 24. Restrictions

Do not:

- Introduce a free production tier.
- Introduce unlimited AI consumption.
- Introduce unapproved production pricing.
- Implement live Stripe payments.
- Make paid AI calls.
- Purchase cloud infrastructure.
- Introduce unnecessary infrastructure.
- Expose credentials.
- Send real external communications.
- Delete existing databases.
- Rewrite historical migrations.
- Disable security controls.
- Commit or push changes.
- Begin InvoiceOps.
- Begin OnboardOps.

Production pricing and commercial n8n licensing remain outstanding.

Local user acceptance readiness is not production readiness.

## 25. Final Completion Report

Report every requirement as:

PASS

FAIL

BLOCKED

NOT IMPLEMENTED

Include:

- Existing functionality preserved.
- Newly implemented functionality.
- Worker reliability results.
- Scheduled execution results.
- Concurrency results.
- Traffic management results.
- SQL accounting results.
- n8n integration results.
- AI integration results.
- Test account provisioning results.
- Browser acceptance results.
- Load test results.
- Business value benchmark results.
- Actual automated test counts.
- Files created and modified.
- Database migrations.
- Outstanding blockers.
- Exact startup commands.
- Application URLs.
- Secure credential retrieval instructions.

Do not mark Phase 6 complete until all mandatory acceptance requirements pass.

Continue automatically through non-destructive implementation tasks.

If an external dependency is unavailable, document the blocker and continue independent work.

Begin by saving this instruction to the repository, validating the existing worker retry and timeout implementation, and completing general durable background execution.