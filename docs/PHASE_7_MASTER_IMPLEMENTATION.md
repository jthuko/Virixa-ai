# VIRIXA AI — PHASE 7: PRODUCT REFINEMENT AND COMMERCIAL READINESS PREPARATION

## 1. Objective

Continue development of Virixa AI following the successful completion of Phase 6 local UAT readiness.

The objective of Phase 7 is to transform LeadOps from a technically functional MVP into an intuitive, reliable and commercially presentable business automation product.

Repository:

C:\Users\John\Documents\GitHub\Virixa-ai

Save this entire implementation instruction as:

docs/PHASE_7_MASTER_IMPLEMENTATION.md

Read and preserve the existing requirements in:

- AGENTS.md
- README.md
- docs/PRODUCT_REQUIREMENTS.md
- docs/ARCHITECTURE.md
- docs/DEVELOPMENT_ROADMAP.md
- docs/IMPLEMENTATION_STATUS.md
- docs/PHASE_6_MASTER_IMPLEMENTATION.md
- docs/PHASE_6_COMPLETION_AND_UAT_MASTER.md
- docs/PHASE_6_COMPLETION_REPORT.md
- docs/PHASE_6_VALIDATION.md
- docs/LEADOPS_USER_ACCEPTANCE_GUIDE.md
- docs/LEADOPS_TEST_ACCOUNTS.md
- docs/WORKFLOW_EXECUTION_ARCHITECTURE.md
- docs/TRAFFIC_AND_SCALABILITY.md
- docs/N8N_INTEGRATION.md
- docs/SECURITY.md
- docs/AI_COST_MANAGEMENT.md

Inspect the current working tree before making changes.

Preserve existing functionality and user modifications.

This is an implementation instruction, not another broad repository audit.

## 2. Product Strategy

Virixa AI remains a B2B business workflow automation platform.

The fundamental product principles are:

- Business rules first.
- AI only when necessary.
- Human approval for sensitive actions.
- Predictable operating costs.
- Transparent usage accounting.
- Secure organization isolation.
- Reliable workflow execution.
- Simple customer experience.
- Minimal infrastructure expenses.
- Reusable automation infrastructure.

LeadOps is the first commercial automation solution.

InvoiceOps and OnboardOps will follow after LeadOps has completed its acceptance and commercial readiness milestones.

Do not reposition Virixa AI as a generic chatbot, AI agent builder or technical workflow development platform.

Customers purchase business outcomes, not access to AI models or orchestration infrastructure.

## 3. Preserve the Existing Technical Architecture

Continue using the existing technology stack:

- React and TypeScript frontend.
- Existing Next.js application architecture.
- ASP.NET Core Web API.
- ASP.NET Core Identity.
- Entity Framework Core.
- SQL Server.
- SQL Server durable execution queue.
- ASP.NET Core background workers.
- Private n8n orchestration.
- Provider-independent AI abstraction.
- Development-only simulated AI provider.

Preserve the modular monolith architecture.

Do not introduce microservices, Kubernetes, Redis, RabbitMQ or additional infrastructure unless a demonstrated requirement exists and the product owner approves it.

Maintain reusable shared services for future Virixa AI automation solutions.

## 4. Phase 6 Verified Baseline

The latest completion report confirms:

- Authentication and authorization passed.
- Organization isolation passed.
- Paid admission enforcement passed.
- Signed webhook intake passed.
- Website form intake passed.
- Deterministic qualification and assignment passed.
- Human approvals passed.
- Durable background execution passed.
- Worker interruption and recovery passed.
- Scheduled execution with competing schedulers passed.
- Live n8n round-trip execution passed.
- Bounded AI simulation passed.
- Authenticated desktop and mobile Chrome journeys passed.
- Twenty SQL accounting assertions passed.
- Eight relational rejection cases passed.
- Four scheduling assertions passed.

The reusable UAT environment contains:

- Six test organizations.
- Nine Identity accounts.
- Five demonstration workflows.
- Five actionable approvals.
- Eighty-seven synthetic leads following testing.

The load test reported:

- 10 concurrent submissions: 10 completed.
- 50 concurrent submissions: 50 completed.
- 100 concurrent submissions: 52 completed and 48 controlled HTTP 503 responses.
- 112 admitted leads assigned correctly.
- Zero duplicate executions.
- Zero duplicate charges.

Preserve these validated capabilities.

Do not interpret these local results as guaranteed production capacity.

## 5. Phase 7 Implementation Order

Execute the following milestones in sequence:

1. Verify the local development environment.
2. Resolve outstanding Phase 6 reliability issues.
3. Improve the shared visual design system.
4. Improve the public landing page.
5. Improve registration and customer onboarding.
6. Redesign the authenticated dashboard where necessary.
7. Improve LeadOps management.
8. Simplify workflow configuration.
9. Improve scheduling.
10. Improve human approval management.
11. Simplify integration configuration.
12. Improve usage and billing presentation.
13. Improve notifications and operational visibility.
14. Improve responsive design and accessibility.
15. Complete security and reliability regression testing.
16. Complete customer journey validation.
17. Prepare commercial readiness documentation.
18. Produce the Phase 7 completion report.

Continue automatically through routine non-destructive implementation.

## 6. Local Environment Verification

Use the existing startup utility:

.\scripts\Start-LeadOpsTestEnvironment.ps1 -InitializeFixtures

Primary frontend URL:

http://localhost:3000/login

Primary test account:

owner@virixa.test

Retrieve credentials using:

docs/LEADOPS_TEST_ACCOUNTS.md

Verify:

- SQL Server connectivity.
- Approved local validation database.
- Current EF Core migrations.
- Latest backend Release build.
- Frontend availability.
- Background worker availability.
- n8n availability.
- Existing UAT fixtures.
- Authentication.
- Organization membership.
- Paid test entitlement.

Do not reset existing UAT data automatically.

Do not regenerate passwords unnecessarily.

Do not expose credentials in documentation or logs.

Use the previously validated n8n version unless an approved upgrade is required.

Startup command:

npx --yes n8n@2.8.4

Health endpoint:

http://localhost:5678/healthz

## 7. Resolve Outstanding Phase 6 Reliability Issues

Complete the remaining unverified scenarios before declaring operational readiness.

### 7.1 Late n8n Callback Recovery

Test:

- n8n unavailable during dispatch.
- n8n becomes available after an outage.
- Delayed callback.
- Duplicate callback.
- Callback after execution timeout.
- Callback after retry scheduling.
- Callback after application restart.
- Callback after execution cancellation.
- Callback after an execution has already completed.

Ensure stale or unauthorized callbacks cannot:

- Complete the wrong execution.
- Modify another organization's data.
- Duplicate a protected action.
- Duplicate usage charges.
- Override a terminal execution state.

Persist uncertain external outcomes and reconcile them safely.

Do not automatically retry external operations when doing so could duplicate an irreversible action.

### 7.2 Safe Retry After HTTP 503

The previous load test returned 48 controlled HTTP 503 responses during 100 concurrent submissions.

Improve the customer experience around capacity exhaustion.

Implement or verify:

- Appropriate Retry-After guidance where supported.
- Stable idempotency keys across retries.
- Bounded exponential backoff with jitter.
- Clear frontend retry messaging.
- Retry-safe signed webhook submissions.
- Safe website form resubmission.
- Preservation of unsent form data where appropriate.
- No duplicate executions or charges after retries.

Distinguish between requests that were durably accepted and requests that were rejected before admission.

Do not display a successful submission message for a request that was not accepted.

Document integration retry requirements.

Run another isolated load test and verify that rejected submissions can be safely retried.

### 7.3 Test Environment Reset

Validate the reset utility against an explicitly authorized disposable local database.

Verify:

- Dry-run mode.
- Test-owned record identification.
- Explicit confirmation.
- Preservation of unrelated records.
- Preservation of database migrations.
- Safe fixture recreation.

Do not perform destructive reset operations against the existing validation database without explicit product owner approval.

### 7.4 Password Rotation

Validate:

- Secure test password rotation.
- Old password rejection.
- New password authentication.
- Appropriate session invalidation.
- Secure credential file updates.
- Preservation of organization membership.
- No credential exposure.

Use a disposable test account or isolated test environment.

## 8. Shared Visual Design System

Preserve the existing Virixa AI sky-blue branding.

Improve visual consistency across the public website and authenticated workspace.

Establish reusable design standards for:

- Typography.
- Heading hierarchy.
- Spacing.
- Buttons.
- Form controls.
- Cards.
- Tables.
- Navigation.
- Status indicators.
- Dialogs.
- Notifications.
- Empty states.
- Loading states.
- Error states.
- Confirmation messages.

Use a professional enterprise SaaS appearance.

Avoid:

- Excessive gradients.
- Unnecessary animations.
- Oversized decorative elements.
- Excessive card usage.
- Inconsistent spacing.
- Generic AI-generated visual styling.
- Unnecessary technical terminology.
- Artificial dashboard metrics.

Reuse existing frontend components where practical.

Do not unnecessarily rewrite the entire frontend.

## 9. Public Landing Page

Review and improve the existing landing page.

The landing page must communicate what Virixa AI does within the first few seconds.

Suggested primary headline:

Automate Your Business. Not Just Your Tasks.

Suggested supporting message:

Virixa AI helps businesses automate repetitive operations, qualify leads, reduce administrative work and maintain control over important decisions.

LeadOps should remain the primary available solution.

Present InvoiceOps and OnboardOps as upcoming solutions, not currently available products.

### Landing Page Sections

Include or improve:

- Hero section.
- Business problems addressed.
- LeadOps overview.
- How Virixa AI works.
- Business benefits.
- Product screenshots or authentic product previews.
- Human approval and operational control.
- Usage transparency.
- Integration capabilities.
- Security and organization isolation.
- Frequently asked questions.
- Calls to action.

Use actual implemented capabilities.

Clearly distinguish simulated AI from production AI availability.

Do not invent customer testimonials, customer logos, performance guarantees or financial savings.

Do not claim integrations that have not been implemented.

Do not introduce a free production tier or unapproved pricing.

## 10. Customer Registration and Onboarding

Design a guided onboarding experience for nontechnical business owners.

Suggested onboarding flow:

### Step 1 — Create Account

Collect only necessary registration information.

### Step 2 — Create Organization

Collect:

- Organization name.
- Industry where useful.
- Business size where useful.
- Organization time zone.

Avoid unnecessary mandatory fields.

### Step 3 — Choose Business Objective

Allow customers to identify objectives such as:

- Respond to leads faster.
- Automatically qualify inquiries.
- Assign leads to the appropriate employees.
- Reduce repetitive administrative work.
- Improve lead tracking.
- Require approval for important actions.

### Step 4 — Configure Lead Sources

Present supported sources:

- Manual entry.
- Website form.
- Signed webhook.
- Other integrations only where implemented.

### Step 5 — Configure Qualification

Provide editable rule templates.

Allow customers to define qualification criteria without writing code.

### Step 6 — Configure Assignment

Allow customers to choose responsible team members and assignment rules.

### Step 7 — Test Automation

Allow a controlled test using synthetic data.

Test execution must respect entitlement and usage controls.

Do not create an unrestricted free execution path.

### Step 8 — Review and Activate

Show:

- Selected workflow.
- Lead source.
- Qualification rules.
- Assignment rules.
- Approval requirements.
- Expected allowance consumption.
- Integration readiness.

Require explicit workflow activation.

Allow customers to save progress and resume onboarding later.

Persist onboarding state securely within the correct organization.

## 11. Authenticated Dashboard

Improve the dashboard to communicate immediate business value.

The dashboard should answer:

- How many leads has my business received?
- How many were qualified?
- How many were assigned?
- Which leads require attention?
- Which workflows are active?
- Are any workflows failing?
- How much automation allowance remains?
- Are integrations functioning correctly?

Use actual persisted organization-scoped data.

### Dashboard Metrics

Where supported, display:

- Total leads.
- New leads.
- Qualified leads.
- Assigned leads.
- Leads awaiting review.
- Pending approvals.
- Active workflows.
- Completed executions.
- Failed executions.
- Scheduled executions.
- Remaining workflow allowance.
- AI allowance consumption.

Include meaningful date filters.

Ensure metric definitions are consistent across dashboard and reporting screens.

### Dashboard Sections

Provide:

- Recent leads.
- Recent workflow activity.
- Pending approvals.
- Upcoming scheduled executions.
- Integration health.
- Usage summary.
- Actionable operational alerts.
- Quick actions.

Suggested quick actions:

- Add lead.
- Create workflow.
- Review approvals.
- Configure integration.
- View usage.

Do not display estimated hours saved or revenue generated unless the methodology is documented and clearly labeled as an estimate.

## 12. LeadOps Workspace

Improve the existing leads management experience.

Support or refine:

- Search.
- Filtering.
- Sorting.
- Pagination.
- Lead status.
- Qualification score.
- Lead priority.
- Assigned employee.
- Lead source.
- Date received.
- Last activity.
- Approval status.

Make it easy to distinguish:

- New leads.
- Qualified leads.
- Unqualified leads.
- Assigned leads.
- Leads awaiting review.
- Leads requiring approval.

### Lead Details

Display:

- Contact information.
- Company information.
- Inquiry details.
- Qualification score.
- Qualification explanation.
- Assignment decision.
- Assigned employee.
- Workflow execution history.
- Approval history.
- Activity timeline.
- AI involvement where applicable.

Explain why a lead received a particular qualification score.

Explain why a lead was assigned to a particular employee.

Use human-readable explanations derived from actual recorded decisions.

Do not fabricate explanations using AI.

### Manual Actions

Where authorized, support:

- Updating lead information.
- Reassigning a lead.
- Adding internal notes.
- Updating status.
- Reviewing qualification decisions.
- Requesting permitted reprocessing.

Reprocessing must follow normal admission, entitlement and usage rules.

Record significant changes in the audit history.

## 13. Workflow Configuration Experience

Customers should not need to understand n8n or write code.

Build or refine a guided workflow configuration experience.

Suggested workflow creation sequence:

1. Choose an automation template.
2. Select a trigger.
3. Configure business rules.
4. Configure assignment or actions.
5. Configure human approvals.
6. Configure scheduling if required.
7. Review configuration.
8. Test using synthetic data.
9. Publish and activate.

### Workflow Templates

Provide templates based on actual supported functionality:

- Standard lead qualification.
- Website inquiry qualification.
- Signed webhook lead processing.
- High-priority lead assignment.
- Human approval workflow.
- AI-assisted ambiguous lead qualification.
- Supported private n8n orchestration.

Clearly label development-only AI capabilities.

### Workflow Lifecycle

Support or refine:

- Draft.
- Published.
- Active.
- Paused.
- Archived where supported.

Maintain immutable published workflow versions.

Editing an active workflow must not silently modify executions already admitted under an earlier version.

Provide validation before publishing.

Display understandable configuration errors.

Do not expose arbitrary executable code, unrestricted n8n editing or unauthorized external actions.

## 14. Business Rules Configuration

Improve qualification and assignment rule configuration.

Allow customers to configure supported conditions involving:

- Budget.
- Service category.
- Geographic region.
- Urgency.
- Company information.
- Email domain.
- Lead source.
- Required information.
- Keywords.
- Existing supported lead attributes.

Provide:

- Clear condition labels.
- Supported operators.
- Editable score contributions.
- Rule priority.
- Validation.
- Rule activation.
- Rule explanations.
- Sample lead evaluation.

A sample rule evaluation should show:

- Which rules matched.
- Which rules did not match.
- Total qualification score.
- Resulting qualification category.
- Proposed assignment.
- Whether human review is required.

Use the existing deterministic rules engine.

Do not implement a separate frontend-only rules engine that could produce inconsistent results.

## 15. Scheduling Experience

Scheduling is shared automation infrastructure that should eventually support LeadOps, InvoiceOps and OnboardOps.

Improve the customer-facing scheduling interface.

Support existing scheduler capabilities through understandable options such as:

- One-time execution.
- Daily execution.
- Weekly execution.
- Monthly execution.
- Supported custom recurring intervals.

Only expose recurrence types that the backend can reliably execute.

Include:

- Organization time zone.
- Schedule start date.
- Execution time.
- Next scheduled execution.
- Schedule status.
- Pause and resume.
- Upcoming execution preview.
- Previous execution history.
- Missed execution behavior.
- Overlapping execution behavior.

Clearly explain when a scheduled workflow will consume allowance.

Prevent invalid or excessively frequent schedules.

Preserve tenant isolation and paid entitlement checks.

Test daylight-saving transitions and application restart recovery.

Do not expose raw cron expressions as the default customer experience.

Advanced scheduling may expose technical options only where appropriate.

## 16. Human Approval Experience

Improve the approval workspace.

Provide:

- Pending approval queue.
- Approval history.
- Priority.
- Request creation time.
- Expiration time.
- Related lead.
- Related workflow.
- Requested action.
- Reason approval is required.
- Assigned approver.

Approvers should understand exactly what they are authorizing.

Provide clear approve and reject actions.

Require a reason where existing business policies require one.

Prevent repeated or conflicting decisions.

Display understandable states for:

- Pending.
- Approved.
- Rejected.
- Expired.
- Cancelled.
- Awaiting execution.
- Execution completed.
- Execution failed.

An approval decision must not be presented as successful execution of the protected action until execution actually completes.

Preserve existing authorization and durable continuation behavior.

## 17. Integration Experience

Simplify integration configuration.

Customers should interact with business integration settings rather than internal n8n infrastructure.

For implemented integrations, provide:

- Integration name.
- Connection status.
- Setup instructions.
- Last successful activity.
- Last failure where applicable.
- Connection testing.
- Reconnection instructions.
- Disable or disconnect controls.

For signed webhook integrations, provide:

- Actual endpoint.
- Supported request format.
- Signature requirements.
- Timestamp requirements.
- Example payload.
- Idempotency guidance.
- Retry guidance.
- Safe secret management.

Do not expose webhook signing secrets in public browser code.

For website forms, provide understandable setup instructions.

Keep private n8n configuration restricted to authorized operational users.

Do not expose the internal n8n editor to ordinary customers.

Do not claim Gmail, Outlook, Salesforce, HubSpot, Slack or other integrations are available unless their actual implementation and validation are confirmed.

Future integrations may be labeled as planned.

## 18. Usage and Billing Experience

Improve transparency around automation consumption.

Display actual:

- Subscription status.
- Current billing period.
- Workflow allowance.
- Workflow allowance consumed.
- Reserved allowance.
- Remaining allowance.
- AI allowance where applicable.
- Simulated AI consumption in development.
- Relevant usage history.

Explain the difference between workflow execution allowance and AI usage.

Provide warnings when allowances approach exhaustion.

Use understandable business language rather than requiring customers to understand internal reservation transactions.

Preserve detailed accounting records for authorized investigation.

Ensure usage summaries reconcile with actual SQL Server records.

Do not introduce unapproved commercial pricing.

Do not implement live Stripe payments during Phase 7.

Do not create free production entitlements.

## 19. Workflow Execution History

Improve execution visibility and troubleshooting.

Display:

- Execution identifier.
- Workflow name.
- Published version.
- Trigger source.
- Submission time.
- Queue waiting time where available.
- Execution start time.
- Completion time.
- Execution status.
- Qualification outcome.
- Assignment outcome.
- Approval status.
- AI involvement.
- Usage consumed.
- Retry count.
- Failure explanation.

Provide filters by:

- Workflow.
- Date.
- Status.
- Trigger source.
- Relevant lead.

Provide a readable execution timeline.

Separate customer-facing failure explanations from technical diagnostic details.

Do not expose stack traces, internal credentials or unauthorized data.

Allow permitted retry operations only where safe and consistent with existing accounting policies.

## 20. Notifications and Operational Visibility

Improve the existing notification capabilities or implement minimal in-app notifications where missing.

Support relevant events such as:

- New lead received.
- Lead assigned.
- Approval requested.
- Approval expiring.
- Workflow failed.
- Scheduled execution failed.
- Integration disconnected.
- Allowance approaching exhaustion.
- Allowance exhausted.

Provide:

- Unread notification count.
- Read and unread states.
- Links to relevant authorized records.
- Notification timestamps.
- Organization isolation.

Avoid duplicate notifications during retries.

Do not send real emails, SMS or external messages without approval.

Keep notification architecture extensible for future communication channels.

## 21. Organization and Team Management

Improve the organization settings experience.

Support existing authorized functionality for:

- Organization profile.
- Organization time zone.
- Team members.
- Membership roles.
- Permissions.
- Account settings.
- Password management.
- Security settings.

Clearly distinguish owner, administrator, operational employee and approver permissions using the existing authorization model.

Do not create unnecessary new global roles.

Verify that frontend visibility is not used as a substitute for backend authorization.

## 22. Responsive Design and Accessibility

Validate the public website and authenticated workspace at representative viewport widths:

- 390 pixels.
- 768 pixels.
- 1024 pixels.
- 1440 pixels.

Ensure:

- Navigation remains usable.
- Forms remain readable.
- Buttons remain accessible.
- Tables do not create uncontrolled page overflow.
- Dialogs fit smaller screens.
- Important actions remain visible.
- Dashboard metrics remain understandable.
- Workflow configuration remains usable.

Improve accessibility toward WCAG 2.2 AA requirements.

Verify:

- Keyboard navigation.
- Visible focus indicators.
- Accessible form labels.
- Appropriate heading hierarchy.
- Color contrast.
- Accessible validation messages.
- Dialog focus management.
- Screen reader semantics.
- Reduced-motion preferences.

Do not claim full accessibility compliance without appropriate validation.

## 23. Performance Optimization

Review actual frontend and backend performance.

Measure before making major optimization decisions.

Investigate:

- Dashboard loading time.
- Lead listing queries.
- Workflow history queries.
- Approval queue queries.
- Usage reporting queries.
- Database indexes.
- Pagination.
- Unnecessary API requests.
- Repeated database queries.
- Large frontend bundles.
- Unnecessary component rendering.

Preserve organization-scoped query behavior.

Avoid loading entire database tables into memory.

Do not introduce paid caching infrastructure.

Do not weaken security or accounting integrity to improve performance.

Document measured before-and-after results where available.

## 24. Security and Reliability Hardening

Review and validate:

- Authentication.
- Session handling.
- Password management.
- Authorization.
- Organization isolation.
- Input validation.
- CSRF protection where applicable.
- CORS configuration.
- Webhook authentication.
- Callback authentication.
- Replay protection.
- Rate limiting.
- Secret management.
- Dependency vulnerabilities.
- Audit logging.
- Error handling.
- Sensitive information exposure.

Ensure development-only fixtures and simulated AI providers cannot be enabled accidentally in production.

Verify production configuration fails safely when required secrets or settings are missing.

Do not automatically upgrade major dependencies without compatibility testing.

Document unresolved security findings and their severity.

## 25. Complete Customer Journey Testing

Run an authenticated end-to-end customer journey using the actual application.

### Journey A — New Business Customer

1. Register an account.
2. Create an organization.
3. Verify unpaid subscription restrictions.
4. Apply an authorized development-only test entitlement.
5. Complete onboarding.
6. Configure lead sources.
7. Configure qualification rules.
8. Configure assignment rules.
9. Configure approval requirements.
10. Publish a workflow.
11. Submit a synthetic lead.
12. Verify qualification.
13. Verify assignment.
14. Verify execution history.
15. Verify usage accounting.

### Journey B — Existing Business Customer

Use:

owner@virixa.test

Verify:

- Dashboard accuracy.
- Lead search and filtering.
- Workflow editing.
- Published version preservation.
- Schedule creation.
- Approval processing.
- Integration status.
- Usage reporting.
- Organization settings.

### Journey C — Operational Employee

Use:

sales@virixa.test

Verify permitted lead operations.

Verify unauthorized administrative and approval actions are rejected.

### Journey D — Approver

Use:

approver@virixa.test

Verify approval and rejection behavior.

Verify durable continuation and execution visibility.

### Journey E — Subscription Restrictions

Use:

- unpaid@virixa.test
- exhausted@virixa.test
- expired@virixa.test
- aiexhausted@virixa.test

Verify the appropriate restrictions and customer-facing explanations.

### Journey F — Tenant Isolation

Use:

external@virixa.test

Verify that Summit Business Solutions records cannot be accessed or modified.

### Journey G — Integration Failure

Simulate an approved local integration outage.

Verify:

- Understandable customer-facing status.
- Safe recovery.
- No duplicate protected actions.
- No duplicate usage charges.
- Accurate execution history.

Run supported journeys at desktop and mobile widths.

## 26. Load and Recovery Regression

Repeat isolated synthetic load tests at:

- 10 concurrent submissions.
- 50 concurrent submissions.
- 100 concurrent submissions.

Measure:

- Accepted requests.
- Controlled rejections.
- Successful executions.
- Failed executions.
- Retried requests.
- Successfully recovered requests.
- Duplicate executions.
- Duplicate charges.
- Assignment accuracy.
- Queue waiting time.
- Queue depth.
- Throughput.
- Execution duration.
- Resource consumption where available.

Verify safe retry behavior following controlled capacity rejection.

Do not increase worker limits merely to make benchmark numbers appear better.

Document the actual test environment and configuration.

Do not claim production scalability guarantees.

## 27. Business Value Validation

Improve the existing business value demonstration using synthetic data.

Measure:

- Leads processed.
- Leads qualified automatically.
- Leads assigned automatically.
- Duplicate submissions prevented.
- Percentage processed without AI.
- Percentage requiring AI.
- Simulated AI consumption.
- Manual review requirements.
- Approval outcomes.
- Assignment accuracy.
- Average execution duration.

Where estimating administrative time savings, clearly document:

- Assumed manual processing time.
- Measured automated processing time.
- Calculation methodology.
- Limitations.

Do not present estimated savings as measured customer outcomes.

Prepare a reproducible demonstration that can be used during future customer presentations.

## 28. Commercial Readiness Preparation

Prepare the product for subsequent commercial implementation without activating paid services.

Document requirements for:

- Production subscription plans.
- Workflow allowance pricing.
- AI usage pricing.
- Stripe integration.
- Subscription lifecycle management.
- Production AI provider selection.
- Model selection and cost limits.
- Commercial n8n licensing.
- Production hosting.
- Domain and TLS configuration.
- Database backups.
- Disaster recovery.
- Monitoring.
- Alerting.
- Operational support.
- Customer onboarding.
- Privacy policy.
- Terms of service.
- Data retention.
- Account cancellation.
- Customer data export and deletion.

Identify dependencies, risks and required product owner decisions.

Do not activate live payments.

Do not purchase infrastructure.

Do not make paid AI calls.

Do not assume the existing n8n license permits the intended commercial deployment.

## 29. Shared Infrastructure for Future Ops

Ensure improvements remain reusable for future Virixa AI solutions.

Shared capabilities should include:

- Authentication.
- Organization management.
- Subscription enforcement.
- Usage accounting.
- Workflow configuration.
- Workflow execution.
- Scheduling.
- Worker recovery.
- Human approvals.
- Integration management.
- AI usage controls.
- Notifications.
- Audit history.
- Reporting.
- Shared frontend components.

Avoid introducing LeadOps-specific dependencies into generic infrastructure.

Do not implement InvoiceOps or OnboardOps business functionality during Phase 7.

Document how future Ops can reuse existing capabilities.

## 30. Required Documentation

Create:

- docs/PHASE_7_MASTER_IMPLEMENTATION.md
- docs/PHASE_7_VALIDATION.md
- docs/PHASE_7_COMPLETION_REPORT.md
- docs/PRODUCT_DESIGN_SYSTEM.md
- docs/CUSTOMER_ONBOARDING.md
- docs/CUSTOMER_JOURNEY_TESTING.md
- docs/OPERATIONAL_RECOVERY.md
- docs/COMMERCIAL_READINESS_CHECKLIST.md
- docs/PRODUCTION_DEPLOYMENT_REQUIREMENTS.md

Update:

- docs/IMPLEMENTATION_STATUS.md
- docs/DEVELOPMENT_ROADMAP.md
- docs/ARCHITECTURE.md
- docs/LEADOPS_IMPLEMENTATION.md
- docs/LEADOPS_USER_ACCEPTANCE_GUIDE.md
- docs/LEADOPS_TEST_ACCOUNTS.md
- docs/LEADOPS_BUSINESS_VALUE_VALIDATION.md
- docs/TRAFFIC_AND_SCALABILITY.md
- docs/SECURITY.md
- docs/N8N_INTEGRATION.md
- docs/AI_COST_MANAGEMENT.md

Update documentation after each milestone.

Do not defer documentation until the end.

Record actual implementation status, limitations and verification evidence.

## 31. Final Regression Suite

Run all applicable existing and newly implemented tests.

Include:

- Backend Release build.
- Frontend production build.
- TypeScript checks.
- ESLint.
- Unit tests.
- SQL Server integration tests.
- Twenty existing accounting assertions.
- Eight existing relational rejection cases.
- Four existing scheduling assertions.
- Authentication regression.
- Tenant isolation regression.
- Signed intake regression.
- Worker recovery regression.
- Scheduled execution regression.
- Approval regression.
- n8n callback recovery.
- Bounded AI simulation.
- Usage reconciliation.
- HTTP 503 retry recovery.
- Authenticated browser journeys.
- Responsive layout validation.
- Accessibility checks.
- EF Core pending model change check.

Report actual test counts.

Distinguish:

- Passed tests.
- Failed tests.
- Skipped tests.
- Blocked tests.
- Tests requiring manual product owner acceptance.

Do not mark unexecuted tests as passed.

## 32. Implementation Restrictions

Do not:

- Delete existing databases.
- Reset existing UAT fixtures without authorization.
- Rewrite historical migrations.
- Overwrite unrelated user changes.
- Disable security controls.
- Introduce unauthorized entitlement bypasses.
- Introduce a free production tier.
- Introduce unlimited AI consumption.
- Introduce unapproved production pricing.
- Activate live Stripe payments.
- Make paid AI calls.
- Purchase cloud infrastructure.
- Introduce unnecessary paid dependencies.
- Send real external communications.
- Expose credentials.
- Modify unrelated n8n workflows.
- Begin InvoiceOps.
- Begin OnboardOps.
- Commit or push changes.

Continue using local development infrastructure.

## 33. Execution Instructions

Continue automatically through routine non-destructive implementation.

Do not stop after merely producing recommendations or identifying missing functionality.

Implement the improvements.

Stop for product owner approval only when:

- A destructive operation is required.
- Essential credentials are unavailable.
- A material architecture change is required.
- A paid service is required.
- Commercial pricing must be approved.
- A significant product scope change is required.
- A genuine blocker prevents further independent implementation.

If one external dependency is unavailable, continue independent work.

Preserve working functionality throughout Phase 7.

## 34. Final Completion Report

Report each milestone using:

- PASS
- FAIL
- BLOCKED
- PARTIALLY IMPLEMENTED
- IMPLEMENTED BUT UNVERIFIED
- NOT IMPLEMENTED
- AWAITING PRODUCT OWNER ACCEPTANCE

Include:

- Existing functionality preserved.
- Newly implemented functionality.
- User experience improvements.
- Landing page improvements.
- Onboarding improvements.
- Dashboard improvements.
- Workflow configuration improvements.
- Scheduling improvements.
- Approval improvements.
- Integration improvements.
- Usage reporting improvements.
- Reliability defects resolved.
- Security findings.
- Accessibility findings.
- Performance measurements.
- Load test results.
- Business value demonstration results.
- Actual automated test results.
- Database migrations.
- Files created and modified.
- Outstanding blockers.
- Commercial readiness requirements.
- Exact local startup commands.
- Application URLs.
- Manual acceptance checklist.

Provide screenshots of actual authenticated application screens where the development environment supports browser capture.

Do not fabricate screenshots or substitute mockups for runtime verification.

## 35. Phase 7 Definition of Done

Phase 7 is ready for product owner acceptance when:

- Existing Phase 6 functionality remains operational.
- Outstanding reliability scenarios are resolved or explicitly documented as blockers.
- The landing page accurately communicates business value.
- Customer onboarding is understandable and usable.
- The dashboard displays accurate operational data.
- Lead management is intuitive.
- Workflow configuration does not require technical knowledge.
- Scheduling is accessible to business users.
- Human approvals clearly communicate requested actions.
- Integration setup is understandable.
- Usage consumption is transparent.
- Desktop and mobile journeys are validated.
- Security and accounting regressions pass.
- Safe retry and recovery behavior is validated.
- The reusable UAT environment remains operational.
- Commercial readiness requirements are documented.
- No unauthorized external expenses have been incurred.

Final UAT sign-off must come from the product owner.

Do not declare Virixa AI production-ready merely because Phase 7 development is complete.

Begin immediately by saving this master instruction, verifying the local UAT environment, resolving the outstanding Phase 6 reliability scenarios and proceeding through the product refinement milestones.