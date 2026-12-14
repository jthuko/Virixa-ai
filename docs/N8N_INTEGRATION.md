# n8n integration

The existing local n8n 2.8.4 instance uses http://localhost:5678. The backend Development health route forwards a readiness request to n8n. Configure the local origin with N8n__BaseUrl if different. The direct readiness endpoint returned HTTP 200, and unauthenticated workflow and execution administration returned HTTP 401.

The signed LeadOps intake endpoints authenticate incoming lead sources. They do not act as executor callbacks. The dedicated demonstration workflow, its sanitized export, authenticated outbound dispatch, execution status callbacks and timeout recovery are pending. Keep n8n private and store executor secrets outside source control. Commercial n8n licensing must be verified before production use.

## Server-to-server lead intake

Configure a 32-byte base64 key per organization, workflow and source under LeadOps:IntakeKeys:{organizationId in N format}:{workflowId in N format}:{source}. Use webhook or website-form as the source and keep the key on the sender's server. Send the JSON body over HTTPS outside localhost. Use X-Virixa-Event for the stable delivery ID, X-Virixa-Timestamp for Unix seconds and X-Virixa-Signature for the hexadecimal HMAC-SHA256.

Sign the ASCII string formed by joining the lowercase organization and workflow IDs in N format, source, timestamp, event ID and uppercase hexadecimal SHA-256 of the original request bytes with a single LF between values. Use no trailing LF. A timestamp outside the five-minute window or a signature for another scope is rejected. A valid retry with the same event and payload returns its existing outcome.

The latest local readiness check could not connect to port 5678. Start the already installed instance from its dedicated terminal with `npx --yes n8n@2.8.4` before testing orchestration.

## UAT startup and signed intake

The LeadOps UAT launcher checks the n8n readiness endpoint and reports availability. Deterministic workflows remain usable when the probe fails. The launcher also loads separate DPAPI-protected keys for Summit webhook and website-form ingress. For a synthetic example, run `./scripts/Submit-SignedTestLead.ps1 -Source website-form -Name 'UAT inquiry' -Email 'example@summit.example.test'`. The -Async switch requests durable intake. This signed ingress check exercises Virixa intake. Private dispatch and callbacks require separate verification.


## Private round-trip demo

The sanitized workflow is [n8n/leadops-uat.workflow.json](n8n/leadops-uat.workflow.json). It uses header-authenticated webhook dispatch and posts a synthetic completion to the one-use execution-scoped callback. The backend stores a receipt and updates execution state. No lead data or external communication is involved.

For the dedicated local instance use n8n 2.8.4 on port 5678 and set N8N_USER_FOLDER to the n8n-profile directory in the UAT LocalAppData directory. Initialize and publish with `./scripts/Initialize-LeadOpsN8nUat.ps1`, then restart only the dedicated instance and run `./scripts/Start-LeadOpsTestEnvironment.ps1 -InitializeFixtures`. The initializer creates protected dispatch and callback credentials. Verify by running `./scripts/Test-N8nIntegration.ps1`. Keep production credentials and deployment decisions separate. Commercial licensing remains unresolved.

To restart the local dedicated session after it stops, run `./scripts/Start-LeadOpsN8nUat.ps1`. On a new dedicated profile, use `-InitializeWorkflow` before a listener occupies the port. The startup utility uses the cached pinned 2.8.4 package and preserves existing profile data.

## Deferred callback recovery

Authenticated late callbacks can reconcile executions retained as uncertain. They must match the organization, execution and correlation identifier for an existing dispatch. Deduplicated events acknowledge the prior result. A newly delivered event cannot modify a cancelled or already completed execution. Confirmed backpressure can schedule a bounded retry. Ambiguous dispatch outcomes are held for reconciliation. [Verification](PHASE_7_VALIDATION.md).
