# LeadOps implementation

The ASP.NET Core API resolves the tenant from active membership for session requests. Session cookies are HTTP-only and mutating browser requests require an antiforgery request token. Server-to-server ingestion authenticates each source with a scoped HMAC secret. SQL Server holds the organization, plan, usage, lead and execution records. The public dashboard preview continues to render demonstration data independently.

| Route under /api/organizations/{organizationId}/leadops | Purpose |
|---|---|
| GET and POST /workflows | List workflows and publish a validated immutable version. Publishing requires an owner or administrator and paid workflow capacity. |
| POST /workflows/{workflowId}/leads | Capture a manual lead using an authenticated membership, antiforgery token and Idempotency-Key header. |
| POST /workflows/{workflowId}/intake/webhook | Capture leads from an authenticated webhook. |
| POST /workflows/{workflowId}/intake/website-form | Capture leads from a website server holding its own signing key. |
| GET /leads and GET /leads/{leadId} | Search and paginate organization leads or open a lead and activity history. |
| GET /executions and GET /executions/{executionId} | Inspect recent executions, version, attempts and recorded rule decisions. |

Manual, webhook and website-form requests share admission. A paid current period and available tenant and platform capacity are resolved in the database transaction. A database application lock serializes competitive admissions. Intake creates the workflow hold, lead, attempt, history and settlement inside one transaction. Reusing an idempotency key returns the prior result or conflicts when the payload differs. Normalized tenant email and phone checks also detect an existing lead independently of the request key.

A published version uses explicit qualification fields and operators. Rule priority determines evaluation order. Matching rule points are summed and the first eligible assignment rule selects an active member. The current workflow form exposes the email-domain and score path. The API accepts up to 50 validated rules of each kind, including region and service routing and a default assignment.

The SQL reservation lifecycle supports grant allocation, bounded actual consumption and recovery of expired holds. It keeps unknown provider outcomes held. Deterministic finalization can wait for human approval. The approval queue, decision and cancellation routes persist the outcome against the admitted workflow version. Provider dispatch, scheduling and mocked AI execution are pending. See [validation results](PHASE_6_VALIDATION.md).

Approved LeadOps finalization runs through the [SQL outbox worker](WORKFLOW_EXECUTION_ARCHITECTURE.md). Refresh the execution after approval to see its final status.

## Durable intake and local fixture provisioning

Manual and both signed sources support opt-in asynchronous admission. Send Prefer: respond-async to receive an execution identifier and status URL while deterministic work runs through the durable SQL outbox. The application uses the admitted version and the existing reservation when processing it. See [execution architecture](WORKFLOW_EXECUTION_ARCHITECTURE.md).

The [reusable UAT environment](LEADOPS_TEST_ENVIRONMENT_SPECIFICATION.md) provisions sample data through the same LeadOps workflows and usage accounting.


## Schedules, private orchestration and ambiguous leads

Schedule definitions are organization-scoped. Workflow schedule admission uses the same paid entitlement, usage reservation and deterministic processing as manual intake. The authenticated overview, schedule management, organization settings, integration configuration status and workflow version editor use real organization-owned API data.

The development AI simulator runs only for opted-in workflows when the qualification score is below the threshold, no assignment matches and inquiry text is present. It treats inquiry text as data, validates bounded structured output and leaves qualification, assignment and approvals under deterministic application control. AI accounting reserves the worst-case simulated units and reconciles actual units. The private n8n example exposes no lead content and performs a synthetic callback after approval.

## Phase 7 operator experience

The overview filters persisted activity by date and reports existing states. Lead listings support source filtering and score, date and activity sorting. Authorized teams can add notes and managers can reassign eligible leads with an audit record. Workflow drafts, deterministic sample evaluation and explicit publication are distinct operator actions. Organization setup links these features and retains progress. Daily schedules support optional start dates and separate pause and resume actions.
