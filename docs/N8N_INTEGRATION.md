# n8n integration

The existing local n8n 2.8.4 instance uses http://localhost:5678. The backend Development health route forwards a readiness request to n8n. Configure the local origin with N8n__BaseUrl if different. The direct readiness endpoint returned HTTP 200, and unauthenticated workflow and execution administration returned HTTP 401.

The signed LeadOps intake endpoints authenticate incoming lead sources. They do not act as executor callbacks. The dedicated demonstration workflow, its sanitized export, authenticated outbound dispatch, execution status callbacks and timeout recovery are pending. Keep n8n private and store executor secrets outside source control. Commercial n8n licensing must be verified before production use.

## Server-to-server lead intake

Configure a 32-byte base64 key per organization, workflow and source under LeadOps:IntakeKeys:{organizationId in N format}:{workflowId in N format}:{source}. Use webhook or website-form as the source and keep the key on the sender's server. Send the JSON body over HTTPS outside localhost. Use X-Virixa-Event for the stable delivery ID, X-Virixa-Timestamp for Unix seconds and X-Virixa-Signature for the hexadecimal HMAC-SHA256.

Sign the ASCII string formed by joining the lowercase organization and workflow IDs in N format, source, timestamp, event ID and uppercase hexadecimal SHA-256 of the original request bytes with a single LF between values. Use no trailing LF. A timestamp outside the five-minute window or a signature for another scope is rejected. A valid retry with the same event and payload returns its existing outcome.

The latest local readiness check could not connect to port 5678. Start the already installed instance from its dedicated terminal with `npx --yes n8n@2.8.4` before testing orchestration.

## UAT startup and signed intake

The LeadOps UAT launcher checks the n8n readiness endpoint and reports availability. Deterministic workflows remain usable when the probe fails. The launcher also loads separate DPAPI-protected keys for Summit webhook and website-form ingress. For a synthetic example, run `./scripts/Submit-SignedTestLead.ps1 -Source website-form -Name 'UAT inquiry' -Email 'example@summit.example.test'`. The -Async switch requests durable intake. This signed ingress check exercises Virixa intake. Private dispatch and callbacks require separate verification.

