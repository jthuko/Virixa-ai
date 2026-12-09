# Virixa AI engineering instructions

Virixa AI is a B2B, organization-scoped workflow SaaS. LeadOps is the first MVP. Use deterministic rules first, bounded AI only when needed, and human approval for sensitive actions.

- Preserve React/TypeScript, ASP.NET Core, SQL Server and EF Core. Keep the backend a modular monolith. Treat n8n as a private executor and make .NET the authorization and usage authority.
- Require an active paid subscription and applicable available allowance before billable operations. No free tier, trial, unlimited workflow or AI usage, invented prices, or legacy video allowances.
- Enforce tenant identity, ownership and role on the server. Use explicit DTOs, secret references, redacted logs, idempotency keys and atomic reservations. Avoid live paid AI in tests.
- Preserve migration history and existing data. Review generated SQL before application. Seek approval for destructive changes, paid services, commits or pushes.
- Keep the public preview separate from authenticated routes. Do not simulate successful sign-in or payment.
- Check docs/IMPLEMENTATION_STATUS.md before working. Phase 6 requires review of the database architecture and revised frontend.
