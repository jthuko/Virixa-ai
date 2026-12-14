# Security

- Use ASP.NET Core Identity for credential and session management. Enforce organization membership and resource ownership on each API, background job and callback. Use compound tenant keys to guard against cross-tenant references.
- Authenticate webhook sources with scoped keys or provider signatures, verify replay windows, limit payloads, and deduplicate durably. Rate-limit intake and login. Separate webhook, customer and internal executor credentials.
- Encrypt integration credentials or store them in a secrets store. Store credential references in SQL. Return redacted DTOs and audit identifiers. Exclude secrets, raw provider payloads and unnecessary personal data from logs.
- Treat lead text, mail, documents and AI output as untrusted. AI receives bounded structured tasks, no independent tool authority, and strict output validation. Human decisions govern sensitive actions and are scoped to the reviewed data.
- Define retention for intake, attachments, audit and billing data. Log access and approval decisions. Apply least privilege and use restricted service accounts.
- The initial migration is legacy history. Unauthenticated legacy controllers must remain disabled. Validate authorization, tenant isolation, CSRF where relevant, webhook replay and denial cases before production.

## Phase 5 verification

In a fresh local build, development Swagger published only Health. The eight retired controller routes and sampled private paths returned 404. Active browser pages had no credential submission or payment success screens. The public preview left browser cookies and storage empty. The current application has no billable provider route or execution worker.

The reviewed schema has tenant-scoped foreign keys and restricted business deletes. Runtime tenant authorization, a secret resolver, and SQL-backed tenant and usage integration tests are still pending. The same-tenant execution/version, usage/execution, and allocation/billing period gaps are tracked in [Phase 5 validation](PHASE_5_VALIDATION.md). Require secret references and redacted responses and logs before enabling integration endpoints.

## Phase 7 hardening

Organization scope and server roles govern onboarding, workflow drafts, notifications, lead notes and reassignment. Callback reconciliation remains tied to an authenticated execution correlation. The local dependency check prompted same-major Next.js and React Router fixes. Production configuration and commercial dependencies still require review. [Phase 7 validation](PHASE_7_VALIDATION.md).
