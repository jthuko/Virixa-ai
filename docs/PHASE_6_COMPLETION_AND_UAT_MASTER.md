# VIRIXA AI — PHASE 6 IMPLEMENTATION COMPLETION

## 1. Objective

Resume active implementation of Virixa AI LeadOps using the latest verified audit as the development baseline.

Repository:

C:\Users\John\Documents\GitHub\Virixa-ai

Read:

- AGENTS.md
- docs/PHASE_6_IMPLEMENTATION_AUDIT.md
- docs/PHASE_6_MASTER_IMPLEMENTATION.md
- docs/PHASE_6_VALIDATION.md
- docs/IMPLEMENTATION_STATUS.md
- docs/WORKFLOW_EXECUTION_ARCHITECTURE.md
- docs/LEADOPS_USER_ACCEPTANCE_GUIDE.md

Save this instruction as:

docs/PHASE_6_COMPLETION_AND_UAT_MASTER.md

This is an implementation instruction, not another audit request.

Do not stop after inspecting the repository or reporting missing functionality.

Implement the outstanding requirements and validate each milestone.

## 2. Verified Development Baseline

Preserve the following validated functionality:

- Authentication and authorization.
- Tenant isolation.
- Paid admission enforcement.
- Signed lead intake.
- Deterministic qualification.
- Lead assignment.
- Duplicate prevention.
- Human approvals.
- Durable approval continuation after application restart.
- All 20 SQL usage-accounting assertions.
- All eight relational rejection cases.
- Successful Release build.

The latest API regression ran successfully against port 5198.

Port 5000 was unreachable.

Port 5678 was unreachable.

The validation database contained none of the nine requested test accounts and no Summit Business Solutions organization.

Do not report these missing components as implemented.

## 3. Implementation Milestone A — Reusable Test Environment

Implement the reusable local UAT environment first.

Use actual ASP.NET Core Identity, organization membership, subscription, entitlement, workflow and usage-accounting services.

Do not create a parallel authentication or billing system.

Create a development-only .NET provisioning utility and the following PowerShell scripts:

- scripts/Initialize-LeadOpsTestEnvironment.ps1
- scripts/Test-LeadOpsEnvironment.ps1
- scripts/Reset-LeadOpsTestEnvironment.ps1
- scripts/Start-LeadOpsTestEnvironment.ps1

Restrict provisioning to an explicitly approved isolated local SQL Server database.

Require explicit development or test configuration.

Refuse production and unapproved remote databases.

Provisioning must be idempotent.

Repeated execution must not duplicate organizations, users, subscriptions, grants, workflows or synthetic leads.

Do not silently reset passwords or consumed allowances.

### Test Organizations

Create six isolated organizations:

1. Summit Business Solutions.
2. Unpaid Business.
3. External Business.
4. Exhausted Allowance Business.
5. Expired Subscription Business.
6. AI Allowance Exhausted Business.

### Test Accounts

Create nine accounts:

- owner@virixa.test
- admin@virixa.test
- sales@virixa.test
- approver@virixa.test
- unpaid@virixa.test
- external@virixa.test
- exhausted@virixa.test
- expired@virixa.test
- aiexhausted@virixa.test

Use existing application roles and permissions.

Generate secure passwords and store them in a protected local file excluded from Git.

Provide secure credential retrieval and explicit password rotation instructions.

### Primary Test Organization

Configure Summit Business Solutions with:

- Active test-only paid entitlement.
- A reusable 30-day test billing period.
- 1,000 workflow execution allowances.
- 100,000 simulated AI tokens or equivalent existing credit units.
- $10 simulated AI spending cap.
- Approximately 50 synthetic leads.
- Editable qualification rules.
- Editable assignment rules.
- Approximately five pending approvals.
- Actual persisted execution history where practical.

These are development fixtures, not commercial subscription plans.

Do not introduce a production free tier.

### Demonstration Workflows

Provision the currently supported workflows:

1. Deterministic lead qualification.
2. Signed webhook and website intake.
3. Human approval processing.

Add the following workflows when their underlying functionality is implemented:

4. AI-assisted lead qualification.
5. Private n8n orchestration.

Do not fabricate successful execution history for unsupported functionality.

Clearly report unavailable features as pending.

### Test Organization Restrictions

Verify:

- Unpaid organizations cannot execute paid workflows.
- Exhausted organizations cannot exceed workflow allowances.
- Expired subscriptions cannot authorize new executions.
- External organizations cannot access Summit Business Solutions data.
- AI-exhausted organizations can execute permitted deterministic workflows without AI.

### Acceptance Gate

Actually run the provisioning utility.

Query SQL Server and verify that all six organizations and nine accounts exist.

Verify owner authentication.

Verify active entitlement and allowance balances.

Verify organization-scoped leads, workflows and approvals.

Provide the exact application URL and secure credential retrieval command.

Do not merely create scripts without executing and validating them.

## 4. Implementation Milestone B — Local Startup Utility

Complete:

scripts/Start-LeadOpsTestEnvironment.ps1

The startup utility should:

- Verify installed prerequisites.
- Verify SQL Server connectivity.
- Verify the approved database.
- Check migration status.
- Discover actual backend startup configuration.
- Discover actual frontend startup configuration.
- Start or identify the correct backend instance.
- Start or identify the frontend instance.
- Check application health.
- Check n8n health.
- Report actual application URLs.
- Optionally initialize missing test fixtures through an explicit parameter.

Do not assume port 5000 is the correct backend port.

Resolve frontend and backend configuration consistently.

Prevent duplicate application instances.

Do not terminate unrelated processes.

Do not reset test data automatically.

Do not reinstall dependencies unnecessarily.

n8n unavailability must not prevent deterministic LeadOps testing.

## 5. Implementation Milestone C — Worker Reliability

Validate the existing approval continuation worker.

Run live SQL Server tests covering:

- Transient failures.
- Permanent failures.
- Execution timeouts.
- Exponential retry backoff.
- Maximum retry limits.
- Cancellation during retry.
- Application restart during retry delay.
- Duplicate queued work.
- Repeated approval decisions.
- Subscription expiration before continuation.
- Approver permission revocation before continuation.

Preserve the original published workflow version.

Do not charge previously settled workflow allowances again.

Persist retry history and failure information.

Fix discovered defects and rerun the regression suite.

## 6. Implementation Milestone D — General Durable Background Execution

Extend the existing SQL Server durable queue beyond approval continuation.

Support:

- Manual lead intake.
- Signed webhook intake.
- Website form intake.
- Scheduled execution.
- Approval continuation.
- Retry processing.
- Future n8n execution.
- Future AI-dependent processing.

Preserve existing synchronous API contracts where compatibility requires them.

For asynchronous admission, atomically persist:

- Workflow execution.
- Published workflow version.
- Usage reservation.
- Durable queued work.

Return a persistent execution identifier and retrievable execution status.

Implement valid state transitions for queued, running, awaiting approval, retry scheduled, completed, failed and cancelled executions.

Reuse existing entities and services where appropriate.

Use incremental EF Core migrations only when necessary.

Do not rewrite migration history.

## 7. Implementation Milestone E — Worker Leases and Recovery

Implement:

- Atomic queue claiming.
- Unique worker identifiers.
- Lease ownership.
- Lease expiration.
- Lease renewal.
- Execution heartbeats where appropriate.
- Recovery of abandoned work.
- Protection against stale workers completing reclaimed work.
- Configurable global concurrency.
- Configurable organization concurrency.
- Idempotent execution steps.

Validate using multiple worker instances.

Force worker interruption and verify safe recovery.

Verify that concurrent workers cannot duplicate lead creation, usage charges or protected actions.

For external operations, use provider-supported idempotency and reconciliation.

Do not claim exactly-once external delivery without evidence.

Use SQL Server and ASP.NET Core background services initially.

Do not introduce Redis, RabbitMQ or paid messaging infrastructure.

## 8. Implementation Milestone F — Scheduled Execution

Implement durable scheduled workflow triggers.

Support:

- Schedule creation and editing.
- Activation and deactivation.
- Explicit time zones.
- Next execution time.
- Missed execution policy.
- Overlapping execution policy.
- Daylight-saving behavior.
- Duplicate schedule prevention.
- Execution history.
- Restart recovery.

Scheduled workflows must use the same entitlement, usage reservation and tenant isolation controls as manual workflows.

Test multiple scheduler instances.

Verify that a scheduled occurrence cannot create duplicate executions or charges.

## 9. Implementation Milestone G — Traffic Management

Implement:

- Configurable global worker concurrency.
- Configurable per-organization concurrency.
- Per-organization intake rate limits.
- Queue capacity controls.
- Queue depth monitoring.
- Queue waiting time monitoring.
- Fair scheduling.
- Backpressure.
- Controlled retry behavior.

Prevent one organization from monopolizing available workers.

Reject or defer requests safely when capacity is exhausted.

Do not accept work that cannot be durably persisted.

Do not bypass entitlement or accounting controls under load.

Make limits configurable.

## 10. Implementation Milestone H — Private n8n Integration

Existing local environment:

Node.js v22.23.5

npm 10.9.9

Previously working n8n version: 2.8.4

Startup command:

npx --yes n8n@2.8.4

Health endpoint:

http://localhost:5678/healthz

Verify actual n8n availability.

Do not automatically install the latest n8n version.

Do not delete existing n8n data or credentials.

Implement:

- Replaceable orchestration provider abstraction.
- Authenticated private dispatch.
- Execution correlation identifiers.
- Authenticated callbacks.
- Callback replay protection.
- Duplicate callback prevention.
- Timeout handling.
- Retry handling.
- Execution status synchronization.
- Recovery from uncertain external outcomes.

Create a dedicated LeadOps demonstration workflow.

Save a sanitized workflow export in the repository.

The ASP.NET Core backend remains authoritative for authentication, tenant isolation, entitlement, business rules, approvals, usage accounting and audit records.

n8n must not directly modify billing records or bypass backend authorization.

Do not send real emails or external communications.

If n8n remains unavailable, implement the provider and stub-based integration tests.

Mark live n8n testing as BLOCKED and continue independent implementation.

Commercial licensing remains unresolved.

## 11. Implementation Milestone I — Bounded AI

Implement a provider-independent AI abstraction and development-only stub provider.

Apply deterministic rules first.

Use AI only when required for:

- Ambiguous lead classification.
- Structured information extraction.
- Inquiry summarization.

Implement:

- Strict structured output validation.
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

Verify that deterministic workflows consume zero AI credits.

Verify that insufficient AI allowance prevents unauthorized AI invocation.

Verify that concurrent requests cannot exceed spending limits.

Treat lead content as untrusted input.

AI must never authorize protected actions.

Clearly label simulated usage and costs.

Do not make paid AI calls.

Complete the AI-assisted demonstration workflow in the test environment.

## 12. Implementation Milestone J — Authenticated Workspace

Complete the remaining frontend integration using actual backend data.

Preserve existing sky-blue branding.

Verify:

- Dashboard.
- Leads.
- Lead details and activity.
- Search, filtering and pagination.
- Qualification rules.
- Assignment rules.
- Workflow configuration.
- Scheduled workflows.
- Execution history.
- Execution details.
- Approvals.
- Integrations.
- Usage reporting.
- Billing status.
- Organization settings.
- Membership management.

Execution details must show:

- Published workflow version.
- Trigger source.
- Execution status.
- Rules evaluated and matched.
- Qualification score.
- Assignment reason.
- AI invocation reason.
- Usage consumed.
- Approval decisions.
- Retry history.
- Errors.

Do not expose credentials or unauthorized tenant information.

Do not fabricate dashboard metrics.

Include loading, empty, success and error states.

Run actual authenticated desktop and mobile browser tests.

Keep public demonstration data separate from authenticated customer data.

## 13. Implementation Milestone K — Reusable Verification Scripts

Create or reuse equivalent scripts:

- scripts/Submit-TestLead.ps1
- scripts/Submit-SignedTestLead.ps1
- scripts/Test-DuplicateLead.ps1
- scripts/Test-InvalidWebhookSignature.ps1
- scripts/Test-AmbiguousLead.ps1
- scripts/Test-WorkflowAdmission.ps1
- scripts/Test-TenantIsolation.ps1
- scripts/Test-ApprovalFlow.ps1
- scripts/Test-N8nIntegration.ps1
- scripts/Test-UsageReservations.ps1

Preserve:

- verify-auth-and-tenancy.ps1
- verify-relational-integrity.sql

Discover actual endpoints, request contracts and authentication requirements.

Do not invent API endpoints.

Use actual signature algorithms and request formats.

Return meaningful exit codes.

Keep secrets outside source control.

## 14. Implementation Milestone L — Load Testing

After worker concurrency and traffic management pass validation, conduct isolated synthetic load tests.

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
- CPU and memory consumption where available.

Test multiple organizations concurrently.

Verify tenant isolation and fair scheduling under load.

Report actual measured results.

Do not claim production capacity based solely on local benchmarks.

## 15. Implementation Milestone M — Business Value Validation

Use synthetic business inquiries to measure:

- Unique leads processed.
- Duplicate submissions prevented.
- Successful executions.
- Failed executions.
- Percentage processed without AI.
- Percentage requiring AI.
- Simulated AI costs.
- Average execution duration.
- Manual review requirements.
- Approval outcomes.
- Assignment accuracy against configured rules.

Distinguish measured results from estimated business benefits.

Do not invent customer savings, revenue improvements or production performance.

## 16. Complete Regression and Acceptance Testing

Run:

- Backend Release build.
- Frontend production build.
- TypeScript checks.
- ESLint.
- Unit tests.
- Live SQL Server relational tests.
- Existing 20 accounting assertions.
- Existing eight relational rejection cases.
- Authentication and tenant isolation regression.
- Signed intake regression.
- Background execution tests.
- Worker concurrency and recovery tests.
- Scheduled execution tests.
- Approval tests.
- AI reservation and reconciliation tests.
- n8n integration tests where available.
- Authenticated browser tests.
- EF Core pending model change check.

Report actual test counts, failures and skipped tests.

Do not mark unexecuted tests as passed.

## 17. Documentation

Update:

- docs/PHASE_6_VALIDATION.md
- docs/IMPLEMENTATION_STATUS.md
- docs/PHASE_6_IMPLEMENTATION_AUDIT.md
- docs/WORKFLOW_EXECUTION_ARCHITECTURE.md
- docs/LEADOPS_IMPLEMENTATION.md
- docs/LEADOPS_TESTING.md
- docs/LEADOPS_USER_ACCEPTANCE_GUIDE.md
- docs/LOCAL_DEVELOPMENT.md
- docs/N8N_INTEGRATION.md

Create or complete:

- docs/PHASE_6_COMPLETION_AND_UAT_MASTER.md
- docs/TRAFFIC_AND_SCALABILITY.md
- docs/LEADOPS_TEST_ENVIRONMENT_SPECIFICATION.md
- docs/LEADOPS_TEST_ACCOUNTS.md
- docs/LEADOPS_TEST_SCENARIOS.md
- docs/LEADOPS_BUSINESS_VALUE_VALIDATION.md
- docs/PHASE_6_COMPLETION_REPORT.md

Update documentation after each milestone.

Do not defer all documentation until the end.

## 18. Implementation Execution Rules

Continue automatically through routine non-destructive implementation.

Do not stop after each milestone to request permission.

Stop only when:

- A destructive database operation requires approval.
- Essential credentials are unavailable.
- A material architectural decision requires approval.
- A paid external service is required.
- A genuine blocker prevents further independent work.

When an external dependency is unavailable, continue implementing independent functionality.

Do not conduct another broad audit instead of implementation.

## 19. Restrictions

Do not:

- Delete existing databases.
- Truncate shared tables.
- Rewrite migration history.
- Disable security controls.
- Introduce a production free tier.
- Introduce unlimited AI consumption.
- Introduce unapproved pricing.
- Implement live Stripe payments.
- Make paid AI calls.
- Purchase cloud infrastructure.
- Send real external communications.
- Expose credentials.
- Commit or push changes.
- Begin InvoiceOps.
- Begin OnboardOps.

## 20. Final Handoff

Report every milestone as:

- PASS
- IMPLEMENTED BUT UNVERIFIED
- FAIL
- BLOCKED
- NOT IMPLEMENTED

Include:

- Actual functionality implemented.
- Source files modified.
- Database migrations.
- Test results.
- Runtime verification.
- Outstanding blockers.
- Application URLs.
- Exact startup commands.
- Test environment initialization command.
- Secure test credential retrieval instructions.
- Manual acceptance checklist.

The product owner must be able to log in as owner@virixa.test and test completed LeadOps functionality without manually creating organizations or repeatedly granting one-hour entitlements.

Begin immediately with reusable test environment provisioning and local startup verification.

Then continue through the remaining implementation milestones.