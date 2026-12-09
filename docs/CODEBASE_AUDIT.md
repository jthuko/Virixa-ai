# Codebase audit

Baseline: Development at c2c5987. Recent history: c2c5987 Main, 791fb43 backend, 7dbd6bb Virixa, 6533acd Initial commit. Tracked backend bin/obj artifacts were already dirty at pivot kickoff. The source tree was clean.

| Area | Status | Evidence |
|---|---|---|
| Frontend structure and navigation | IMPLEMENTED | Next.js 16.2.10, React 19.2.4, React Router 7.18.1, TypeScript 5.9.3, Tailwind 4.3.2 and ESLint 9.39.4 in frontend/package.json and package-lock.json. Catch-all route renders the client router. |
| Landing, workspace and preview | PARTIALLY IMPLEMENTED | Landing fetches legacy plans with fallback, dashboard and projects use fixtures, wizard does not save, and preview is a separate public route without session creation. See frontend/components/pages/. |
| Signup, login and payment | MOCKED | frontend/lib/dev-auth.ts used browser-stored plaintext developer passwords and sessions. Payment merely linked to the dashboard. Pro from the API was misread as Starter in signup. |
| API and configuration | IMPLEMENTED | backend/Virixa.Api.csproj targets .NET 9 and uses EF Core 9.0.8, SQL Server and Swashbuckle 6.6.2. backend/Program.cs registers controllers, local CORS, development Swagger and AppDbContext. DefaultConnection uses integrated LocalDB. Frontend used NEXT_PUBLIC_API_URL and NEXT_PUBLIC_DEV_MODE. |
| Legacy database source | IMPLEMENTED | backend/Models/VirixaModels.cs and backend/Data/AppDbContext.cs define User, SubscriptionPlan, UserSubscription, Project, SocialAccount, CreditTransaction, VideoJob, GeneratedVideo and Payment. InitialCreate and the snapshot exist under backend/Migrations/. The migration defines Starter, Growth and Pro seed inserts for the retired video product. |
| Live SQL Server | UNVERIFIED | Read-only connections to the configured database and master failed with SQL/Win32 error 2. Applied history, tables and seed rows could not be read. No migration was applied. |
| API authorization and business services | NOT IMPLEMENTED | CoreControllers.cs accepted raw entities and exposed unscoped GETs and POSTs. Users also supported PUT and DELETE. Password hashes, token fields and caller-supplied billing or credit records crossed the API boundary. No server identity, tenant checks, worker, Stripe lifecycle or AI provider existed. |
| Usage accounting | PARTIALLY IMPLEMENTED | Legacy credit transactions stored an amount and source. No balance, expiry, reservation, idempotency, metering or cost cap. |
| Automated tests | NOT IMPLEMENTED | No test project, frontend test script or CI workflow was found. Root README was minimal. |

Baseline verification from the preceding audit: frontend production build and TypeScript passed, lint reported two synchronous effect-state errors and two unused-variable warnings. Backend build passed. EF reported no pending model changes and warned about three implicit legacy decimal mappings. The frontend root and API Health subsequently returned HTTP 200. Health is liveness only.
