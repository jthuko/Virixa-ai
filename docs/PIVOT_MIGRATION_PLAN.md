# Pivot migration plan

| Decision | Components | Treatment |
|---|---|---|
| Retain | React, Next.js, React Router, TypeScript, EF/SQL Server, ASP.NET controllers, sky-blue tokens, shell and shared cards | Keep existing frameworks and extend reusable presentation. |
| Refactor | Navigation, landing, preview, dashboard, billing, settings, pricing presentation, signup and login UI | Present workflow solutions and honest service availability. Preserve public preview isolation. Use real Identity endpoints when available. |
| Refactor | Context and credit/payment/subscription concepts | Add organization-scoped successors with explicit server ownership and financial invariants. |
| Deprecate | Video projects, jobs, outputs, publishing, social accounts, niche and schedule wizard, video allowances | Retain historical migrations and data. Remove legacy routes from the active product surface. |
| Replace | Developer auth, simulated payment, raw entity CRUD | Use Identity, authenticated DTOs and verified billing. Keep legacy endpoints disabled by default. |

Use an additive migration in the existing migration history. Give pivot tables distinct names where legacy tables already occupy the natural name. Never infer company membership or transfer legacy subscription, payment or credit entitlements to a new organization. After live schema inventory, an approved identity mapping and retention review can drive a separately tested backfill with reconciliation and rollback. Archive legacy data only after approval and verified backups. Keep existing uncommitted generated artifacts intact.
