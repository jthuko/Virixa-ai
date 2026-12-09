# Virixa AI — Phase 6 Master Implementation

## 1. Project Context

Repository:

C:\Users\John\Documents\GitHub\Virixa-ai

Virixa AI is a B2B workflow automation SaaS platform.

The official product strategy is:

- Rules first.
- AI only when necessary.
- Human approval when important.
- Predictable operating costs.
- Secure multi-tenant architecture.
- Auditable business automation.
- Paid subscriptions with controlled usage allowances.
- No free tier or unlimited AI consumption.

LeadOps is the first MVP.

InvoiceOps and OnboardOps will follow after LeadOps has been implemented and validated.

Preserve the existing technology stack:

- React / Next.js and TypeScript.
- ASP.NET Core Web API.
- Entity Framework Core.
- SQL Server.
- ASP.NET Core Identity.
- n8n for internal workflow orchestration.
- Existing sky-blue branding.

Save this master implementation document as:

docs/PHASE_6_MASTER_IMPLEMENTATION.md

Use it as the authoritative implementation guide for Phase 6, alongside the existing product requirements and architecture documentation.

## 2. Verified Local Infrastructure

The following infrastructure is available:

- SQL Server 2025 Developer Edition is installed.
- Node.js v22.23.5 is installed.
- npm v10.9.9 is installed.
- n8n 2.8.4 is running locally.
- n8n browser interface is accessible at http://localhost:5678.
- The n8n health endpoint has been manually verified and returns status: ok.

n8n is launched from a dedicated PowerShell terminal using:

npx --yes n8n@2.8.4

Reuse the existing infrastructure.

Do not reinstall or upgrade these components.

Do not introduce Docker or paid cloud infrastructure.

SQL Server connectivity, live database migration execution, and backend-to-n8n communication still require verification.

## 3. Review Existing Project Documentation

Before modifying code, read:

- AGENTS.md
- README.md
- docs/CODEBASE_AUDIT.md
- docs/PIVOT_MIGRATION_PLAN.md
- docs/PRODUCT_REQUIREMENTS.md
- docs/ARCHITECTURE.md
- docs/DATABASE_DESIGN.md
- docs/PHASE_5_VALIDATION.md
- docs/IMPLEMENTATION_STATUS.md
- docs/SECURITY.md
- docs/AI_COST_MANAGEMENT.md
- docs/DEVELOPMENT_ROADMAP.md
- docs/N8N_INTEGRATION.md, if available
- docs/INVOICEOPS_SPECIFICATION.md
- docs/ONBOARDOPS_SPECIFICATION.md

Inspect the current Git working tree.

Preserve existing user changes and previously completed implementation.

Identify any implementation already completed since the previous report.

Do not unnecessarily rewrite existing components.

If this master prompt conflicts with existing documentation, identify the conflict and resolve it according to the official B2B automation strategy. Report material conflicts before making significant architectural changes.

## 4. Complete Phase 5 — SQL Server Configuration

Detect the installed SQL Server instance and Windows service.

Verify:

- SQL Server version and edition.
- Instance name.
- Service status.
- Windows Authentication.
- Local database connectivity.
- SQL Server catalog accessibility.

Use the actual discovered instance rather than assuming the instance name.

For a default instance, an example development connection string is:

Server=localhost;Database=VirixaAI_Validation;Integrated Security=True;TrustServerCertificate=True;

Use the verified instance name.

Inspect the existing connection-string configuration key before updating it.

Prefer .NET User Secrets or environment-specific configuration.

Do not commit credentials or sensitive configuration.

TrustServerCertificate=True is acceptable only for local development.

Do not require SQL Server Authentication unless Windows Authentication is unavailable.

Do not modify or delete any existing application database.

## 5. Resolve Database Integrity Issues

The Phase 5 review identified three database integrity issues.

### 5.1 Workflow Version Integrity

Ensure that WorkflowStepExecution records reference steps belonging to the same workflow version as their parent WorkflowExecution.

Prevent unrelated workflow versions from being associated.

### 5.2 AI Usage Integrity

Ensure that AIUsageLog records referencing a WorkflowStepExecution belong to the same WorkflowExecution and organization.

Prevent incorrect usage attribution and cross-tenant references.

### 5.3 Billing Period Integrity

Ensure that usage reservation allocations reference credit grants belonging to the same organization and applicable billing period.

Prevent cross-period and cross-tenant credit allocation.

### Implementation Requirements

- Use database-enforced constraints.
- Introduce composite foreign keys and alternate keys where appropriate.
- Review tenant ownership across all affected relationships.
- Review transaction and concurrency behavior.
- Avoid unnecessary duplication.
- Preserve historical migrations.
- Create a new incremental corrective migration.

Investigate the three legacy decimal precision warnings.

Explicitly configure equivalent decimal(18,2) mappings where appropriate.

Verify that these mappings do not introduce unintended schema alterations.

## 6. Complete Live Migration Validation

Create or safely reuse an isolated SQL Server database named:

VirixaAI_Validation

Apply the complete EF Core migration chain, including the corrective migration.

Verify the actual SQL Server catalog.

Inspect:

- Tables.
- Columns.
- Data types.
- Primary keys.
- Foreign keys.
- Composite foreign keys.
- Unique constraints.
- Indexes.
- Identity tables.
- Decimal precision.
- Migration history.
- Seed records.

Verify that:

- All migrations apply successfully.
- No destructive operations are introduced.
- No unapproved business automation prices are seeded.
- Legacy video subscription plans cannot authorize new automation functionality.
- EF Core reports no pending model changes.
- Invalid cross-tenant relationships are rejected.
- Invalid workflow version relationships are rejected.
- Invalid AI usage relationships are rejected.
- Invalid billing period relationships are rejected.

Create automated relational integration tests.

Do not rely exclusively on EF Core InMemory.

Leave VirixaAI_Validation in place.

Do not reset or delete existing databases.

## 7. Validate Local n8n

Use the existing npx-based n8n environment.

Verify:

- Running n8n version.
- Local URL and port.
- Health endpoint availability.
- Backend connectivity.
- Authentication configuration.
- Webhook capabilities.
- Persistence configuration.
- Execution tracking capabilities.

Preserve existing workflows and credentials.

If n8n is not running, report the required startup command:

npx --yes n8n@2.8.4

Do not install another instance.

Prepare configurable backend integration settings.

The ASP.NET Core API must remain responsible for:

- Authentication.
- Authorization.
- Organization isolation.
- Subscription enforcement.
- Usage limits.
- Business rules.
- Human approvals.
- AI cost controls.
- Audit records.

n8n must not bypass these controls.

Commercial n8n licensing remains an unresolved production deployment requirement.

Do not expose n8n directly to customers.

Do not execute unrelated existing workflows.

## 8. Phase 5 Acceptance Gate

Before beginning Phase 6, verify:

- SQL Server connectivity.
- Complete migration execution.
- Live SQL Server catalog verification.
- All three database integrity corrections.
- Cross-tenant relationship protection.
- Automated relational tests.
- Frontend production build.
- Backend build.
- Existing security checks.
- No pending EF Core model changes.

Update docs/PHASE_5_VALIDATION.md with actual results.

If any mandatory check fails, stop Phase 6 implementation and report the exact blocker.

If all mandatory checks pass, automatically proceed into Phase 6.

Unavailable n8n connectivity may block orchestration integration but does not prevent independent authentication, authorization, and deterministic business logic implementation.

# Phase 6 — LeadOps MVP

## 9. Phase 6.1 — Authentication and Authorization

Implement real ASP.NET Core Identity authentication.

Replace pending frontend authentication screens with functional implementations.

Support:

- Registration.
- Login.
- Logout.
- Current user endpoint.
- Secure session management.
- Password validation.
- Account lockout.
- Protected API endpoints.
- Protected frontend routes.
- Authentication error handling.

Use secure HTTP-only cookies or another appropriately justified secure authentication architecture.

Do not store sensitive authentication tokens in browser localStorage.

Implement appropriate CSRF protection for cookie-based authentication.

Configure development CORS explicitly.

Do not simulate authentication success.

Add automated authentication and authorization tests.

## 10. Phase 6.2 — Organizations and Tenant Isolation

Implement organization management.

Support:

- Organization creation.
- Organization membership.
- Organization selection.
- Role-based access control.
- Owner, administrator, and member roles.
- Membership management.
- Organization-scoped API requests.

All customer business data must be organization-scoped.

Derive organization authorization from authenticated membership.

Never trust an organization identifier supplied by the frontend without validating membership.

Implement cross-tenant access tests for reads, writes, updates, and deletes.

Ensure background workers, webhook handlers, workflow executions, and integration callbacks enforce the same tenant boundaries as ordinary API requests.

## 11. Phase 6.3 — Subscription and Usage Enforcement

Implement the subscription entitlement and usage enforcement foundation.

Support:

- Subscription status validation.
- Billing-period tracking.
- Workflow execution allowances.
- AI credit allowances.
- Credit grants.
- Atomic usage reservations.
- Usage reconciliation.
- Expiration.
- Idempotency.
- Concurrent usage protection.
- Organization-level spending controls.
- Platform-level spending controls.

Do not introduce production subscription prices.

Do not implement a free tier.

Do not allow unlimited AI consumption.

Do not implement live Stripe payments yet.

For local integration tests, use explicitly identified test-only entitlement fixtures.

Test fixtures must never grant production access or appear as real paid subscriptions.

Ensure that production functionality fails closed when valid paid entitlements are absent.

Ensure concurrent requests cannot consume the same available credits more than once.

Record usage and financial transactions in auditable records.

## 12. Phase 6.4 — LeadOps Business Functionality

### Business Objective

Help businesses capture incoming leads, qualify them, assign them to the appropriate person, and track follow-up actions without requiring repetitive manual processing.

LeadOps must demonstrate measurable business value through reduced manual work, consistent lead qualification, faster assignment, and improved visibility into lead handling.

### Lead Intake

Support:

- Manual lead creation.
- Authenticated webhook intake.
- Website form integration.
- Input validation.
- Normalization.
- Duplicate detection.
- Source tracking.
- Idempotency.

Design extensible integration interfaces for future Gmail, Outlook, CRM, Slack, and Microsoft Teams integrations.

Do not require paid third-party services for MVP testing.

### Lead Management

Implement:

- Lead listing.
- Search.
- Filtering.
- Pagination.
- Lead details.
- Lead status.
- Qualification score.
- Assigned user.
- Lead activity history.
- Workflow execution history.

All records must be organization-scoped.

### Deterministic Qualification Engine

Build a configurable rules engine.

Support qualification based on:

- Email domain.
- Company name.
- Lead source.
- Geographic region.
- Requested service.
- Budget.
- Urgency.
- Keywords.
- Required fields.

Support configurable rule priorities and scoring.

Record which rules matched and why.

Do not use AI when deterministic rules can produce the required result.

Validate rule configurations before publishing them.

Do not allow arbitrary executable code in customer-supplied rules.

### Assignment Engine

Support:

- Assignment by qualification score.
- Assignment by service category.
- Assignment by geographic region.
- Assignment to designated team members.
- Default assignment rules.

Record all assignment decisions.

Validate that assigned users are authorized members of the same organization.

## 13. Phase 6.5 — Workflow Execution Engine

Implement reliable workflow execution.

Required lifecycle:

1. Receive authenticated trigger.
2. Validate the request.
3. Identify the organization.
4. Verify permissions.
5. Verify subscription entitlement.
6. Check and atomically reserve applicable execution allowances.
7. Detect duplicate requests and prevent duplicate charges.
8. Load the published workflow version.
9. Execute deterministic rules.
10. Determine whether AI is necessary.
11. Reserve AI usage if required.
12. Execute permitted non-sensitive actions.
13. Request human approval before any action requiring approval.
14. Execute approved actions only after authorization.
15. Record results.
16. Reconcile usage.
17. Write audit records.

Support:

- Execution state transitions.
- Step execution tracking.
- Correlation identifiers.
- Idempotency.
- Retry policies.
- Timeouts.
- Failure recovery.
- Cancellation.
- Error reporting.

Do not permit retries to create duplicate leads, duplicate notifications, or duplicate usage charges.

Persist execution state so interrupted workflows can recover safely.

Use transactional boundaries and the existing outbox infrastructure where appropriate.

Do not rely exclusively on in-memory execution state.

## 14. Phase 6.6 — Human Approval System

Implement approval requests for sensitive workflow actions.

Support:

- Pending approvals.
- Approval assignment.
- Approve.
- Reject.
- Decision reason.
- Approval history.
- Authorization checks.
- Workflow continuation after approval.

An AI response must never independently authorize a sensitive business action.

Record every approval decision in the audit trail.

Ensure rejected or expired approvals cannot trigger the associated action.

Ensure concurrent or repeated approval submissions cannot execute an action multiple times.

## 15. Phase 6.7 — n8n Integration

Integrate the local n8n environment with the LeadOps execution engine.

Use a provider abstraction so n8n is replaceable if necessary.

Implement:

- Configurable n8n endpoint.
- Secure webhook communication.
- Request authentication.
- Correlation identifiers.
- Execution status callbacks.
- Timeout handling.
- Retry protection.
- Duplicate callback prevention.
- Execution history synchronization.

Create a dedicated local LeadOps demonstration workflow.

Do not modify unrelated existing n8n workflows.

The demonstration workflow must not send real external emails, contact customers, or invoke paid services.

The backend must authorize actions before n8n executes them.

n8n must not directly modify Virixa AI billing or credit records.

Authenticate and validate incoming execution callbacks.

Reject replayed, unauthorized, or mismatched callbacks.

Keep integration secrets outside source control.

Document how to import, configure, and test the demonstration workflow.

Store a sanitized, reproducible workflow export in the repository without credentials.

## 16. Phase 6.8 — Selective AI Integration

Implement a provider-independent AI service abstraction.

Use a mocked provider for local development.

AI may be used for:

- Extracting structured information from unstructured lead messages.
- Classifying ambiguous lead intent.
- Summarizing incoming inquiries.
- Handling cases where deterministic qualification is insufficient.

AI must not be used unnecessarily.

Implement:

- Strict structured output schemas.
- Input validation.
- Output validation.
- Maximum token limits.
- Maximum retry limits.
- Model configuration.
- Cost estimation.
- Atomic usage reservations.
- Actual usage reconciliation.
- AI usage logging.
- Prompt injection safeguards.
- Safe fallback behavior.

Treat incoming lead content as untrusted data.

Do not allow incoming messages to override system instructions or authorize tool execution.

Do not make paid AI calls.

### AI Cost Management Requirements

Before invoking an AI provider:

1. Confirm that deterministic processing is insufficient.
2. Verify the organization's subscription.
3. Verify available AI credits.
4. Verify organization spending limits.
5. Verify platform spending limits.
6. Estimate the maximum possible cost.
7. Atomically reserve the required allowance.
8. Apply configured model, token, and retry limits.

After execution:

1. Validate the provider response.
2. Record actual token usage.
3. Calculate actual or simulated provider cost.
4. Reconcile reserved and consumed credits.
5. Release unused reservations.
6. Record the execution outcome.
7. Write the appropriate audit records.

Clearly distinguish simulated provider usage from actual billable usage.

If an AI request fails, reconcile the reservation according to known consumption. Do not assume that a failed provider request necessarily incurred zero cost.

## 17. Phase 6.9 — Frontend Integration

Connect the existing frontend to the real backend.

Preserve the existing visual design and sky-blue branding.

Implement functional pages for:

- Authentication.
- Organization management.
- Dashboard.
- Leads.
- Lead details.
- Qualification rules.
- Assignment rules.
- Workflows.
- Executions.
- Execution details.
- Approvals.
- Integrations.
- Usage.
- Billing status.
- Settings.

Replace private workspace mock data with actual API data.

Keep the public dashboard preview separate and clearly labeled as demonstration data.

Do not expose sensitive credentials, internal prompts, or private customer information.

Display meaningful loading, empty, success, and error states.

Ensure desktop and mobile usability.

### Dashboard Requirements

Display actual organization-scoped metrics where implemented:

- Total leads.
- Qualified leads.
- Assigned leads.
- Leads awaiting review.
- Active workflows.
- Workflow executions.
- Successful executions.
- Failed executions.
- Pending approvals.
- Available usage allowance.
- AI credits consumed.
- Connected integrations.

Do not fabricate metrics.

### Execution Details

Show:

- Execution identifier.
- Workflow version.
- Trigger source.
- Execution status.
- Individual execution steps.
- Rules evaluated.
- Rules matched.
- Qualification decisions.
- Assignment decisions.
- Whether AI was required.
- Why AI was required.
- Usage consumed.
- Approval decisions.
- Error and retry history.

Exclude secrets and unnecessary sensitive data.

## 18. Phase 6.10 — Automated Testing

Create or extend the backend automated test project.

Include unit, integration, and end-to-end tests where appropriate.

Test:

- Authentication.
- Authorization.
- Organization membership.
- Cross-tenant access rejection.
- Database constraints.
- Subscription enforcement.
- Credit reservations.
- Concurrent credit consumption.
- Credit reconciliation.
- Lead normalization.
- Lead deduplication.
- Qualification scoring.
- Assignment rules.
- Workflow execution.
- Human approvals.
- AI structured output validation.
- AI cost controls.
- Prompt injection handling.
- Retry behavior.
- Idempotency.
- n8n callback authentication.
- Failure recovery.

Use isolated test data and databases.

No paid external services may be required to run the test suite.

Run:

- Frontend production build.
- TypeScript validation.
- ESLint.
- Backend build.
- EF Core pending model change verification.
- Unit tests.
- Relational integration tests.
- End-to-end tests.

Report actual test counts and failures.

Do not claim a test passed unless it was executed successfully.

## 19. LeadOps End-to-End Acceptance Scenarios

### Scenario A — Deterministic Lead Qualification

Demonstrate the following using an isolated local test environment:

1. Register a test user.
2. Create an organization.
3. Establish a test-only entitlement.
4. Configure qualification rules.
5. Configure assignment rules.
6. Activate a LeadOps workflow.
7. Submit a sample lead.
8. Validate and normalize the lead.
9. Check for duplicates.
10. Execute deterministic qualification.
11. Assign the lead.
12. Request approval if configured.
13. Resolve the approval.
14. Complete the workflow.
15. Display execution history.
16. Display lead activity history.
17. Verify audit records.
18. Verify usage accounting.
19. Submit the same request again.
20. Verify that duplicate processing does not occur.
21. Attempt access from a different organization.
22. Verify that access is denied.

Confirm that no AI provider was invoked when deterministic rules were sufficient.

### Scenario B — Ambiguous Lead Requiring AI

Run a second scenario using the mocked AI provider for an ambiguous lead.

Verify:

- Deterministic processing is attempted first.
- The reason for AI invocation is recorded.
- Usage is reserved before invocation.
- Structured output is validated.
- Usage is correctly reconciled.
- The lead is processed successfully.
- Audit records distinguish simulated AI usage.

### Scenario C — Insufficient Entitlement

Submit a lead or initiate a workflow without the required entitlement.

Verify:

- Execution is rejected.
- No unauthorized AI invocation occurs.
- No external action occurs.
- No negative credit balance occurs.
- The rejection is recorded appropriately.

### Scenario D — Failure and Recovery

Simulate an n8n timeout or execution failure.

Verify:

- Execution state is persisted.
- Retry limits are enforced.
- Duplicate actions do not occur.
- Duplicate charges do not occur.
- Recovery is safe.
- The failure is visible in execution history.

### Scenario E — Human Approval Rejection

Configure a workflow action that requires approval.

Reject the approval.

Verify that the protected action never executes and that the decision is recorded.

## 20. Documentation

Update all relevant existing documentation.

Create or update:

- docs/PHASE_6_MASTER_IMPLEMENTATION.md
- docs/LEADOPS_IMPLEMENTATION.md
- docs/LEADOPS_TESTING.md
- docs/LOCAL_DEVELOPMENT.md
- docs/N8N_INTEGRATION.md
- docs/PHASE_6_VALIDATION.md

Document:

- Architecture changes.
- Database changes.
- API endpoints.
- Local startup instructions.
- Environment configuration.
- Authentication architecture.
- Tenant isolation.
- Rules engine behavior.
- Workflow execution.
- n8n integration.
- AI cost controls.
- Automated test results.
- Known limitations.
- Outstanding production requirements.

Keep docs/IMPLEMENTATION_STATUS.md updated throughout implementation.

Record completed milestones and remaining work so future development sessions can resume without relying on previous conversation history.

## 21. Execution Rules

Continue through all approved, non-destructive implementation tasks without stopping for routine decisions.

Complete and validate each milestone before advancing to dependent milestones.

Do not:

- Delete existing databases.
- Rewrite historical migrations.
- Overwrite unrelated user changes.
- Purchase infrastructure.
- Make paid AI calls.
- Introduce unapproved production pricing.
- Implement live Stripe payments.
- Expose credentials.
- Send real external communications.
- Commit or push changes.
- Begin InvoiceOps or OnboardOps implementation.

Stop only for genuine blockers, destructive operations, missing essential credentials, material architecture changes, or actions requiring additional approval.

Do not replace working functionality with mock implementations unless explicitly required for isolated testing.

Do not claim production readiness while licensing, billing, security, or operational requirements remain unresolved.

## 22. Final Delivery Report

Provide:

1. Phase 5 acceptance results.
2. SQL Server instance and version.
3. Database migration results.
4. Database integrity corrections.
5. Tables and relationships verified.
6. Phase 6 implementation status.
7. API endpoints implemented.
8. Frontend functionality implemented.
9. n8n integration results.
10. Automated test counts and results.
11. Build results.
12. End-to-end acceptance results.
13. Files created and modified.
14. Exact commands required to run the application.
15. Outstanding blockers.
16. Remaining production requirements.
17. Recommended next development milestone.

For each acceptance criterion, explicitly report PASS, FAIL, BLOCKED, or NOT IMPLEMENTED.

Distinguish verified runtime behavior from source-level implementation.

Conclude with a definitive assessment of whether LeadOps is ready for local user acceptance testing.

Begin immediately by saving this master implementation document into the repository, reviewing existing implementation status, discovering the installed SQL Server instance, and resolving the remaining Phase 5 blockers.
