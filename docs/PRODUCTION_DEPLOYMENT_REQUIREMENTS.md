# Production deployment requirements

Deploy the existing ASP.NET Core modular monolith, Next.js frontend, and SQL Server. Place n8n behind a private network boundary and allow only the API and callback paths required for approved workflows. Keep the API authoritative for entitlement, authorization, usage and correlation.

Require a deployment-approved domain and TLS configuration, production secrets in a managed store, per-environment connection strings, durable ASP.NET Core Data Protection keys, and a documented key rotation procedure. Confirm that development fixture admission and AI simulation are disabled.

Review EF migration SQL before deployment. Use tested SQL Server backups, restore drills, and explicit recovery time and recovery point targets. Require healthy service probes, alerting on queue delay, eligible work, uncertain external outcomes, authentication anomalies, and usage exhaustion. Verify log redaction and privacy retention before onboarding customers.

Approve capacity targets using measurements in a representative environment. The local load tests provide test evidence for replay and backpressure. Hosting, monitoring, backup ownership, escalation contacts, customer support, and commercial licenses require sign-off.
