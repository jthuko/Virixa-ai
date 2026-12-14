# Development roadmap

1. Record the audit and preserve working components and migration history.
2. Define product, architecture, security, usage and tenant schema. Review additive SQL and the revised frontend.
3. After review, deliver LeadOps in this order: Identity and organizations with tenant tests, verified paid entitlements and quota controls, deterministic intake and deduplication, versioned rules and assignments, execution and audit history, approvals and retry recovery, then bounded optional AI and integration adapters.
4. Validate LeadOps end to end against the product criteria. Use an isolated SQL database and mocked AI, Stripe and orchestration adapters for automated tests. Cover rule scoring, schema validation, tenant denial, subscription gates, concurrent reservations, expiration, duplicate events, approvals and recovery.
5. Prepare InvoiceOps and OnboardOps from the validated foundation. Gate commercial n8n use on licensing review and external service spend on approval.

## Phase 7 refinement

Focus on LeadOps usability, runtime recovery, real customer-journey validation, and commercial preparation. Product owner acceptance precedes production enablement. InvoiceOps and OnboardOps remain upcoming. [Phase 7 master implementation](PHASE_7_MASTER_IMPLEMENTATION.md).
