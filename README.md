# Virixa AI

Virixa AI is a B2B business workflow automation platform for teams that want to configure operational solutions without building automation from scratch. LeadOps is the first planned solution. InvoiceOps and OnboardOps follow after LeadOps validation.

Rules first. AI when necessary. Humans when important.

## Local development

Use Node.js, npm, the .NET 9 runtime and a compatible SDK. SQL Server is needed to exercise persistence.

- Frontend: from frontend/, run npm ci if dependencies are missing, then npm run dev. Open http://localhost:3000.
- API: from backend/, run dotnet restore if needed, then dotnet run --launch-profile http. Health is available at http://localhost:5000/Health.
- Provide a local SQL Server connection through ConnectionStrings__DefaultConnection. Keep credentials outside source control. Use the same hostname for the local frontend and API so the session cookies are same-site. Set NEXT_PUBLIC_API_URL to the local API origin, or route /api to ASP.NET on the same production origin.
- Review [database design and migration commands](docs/DATABASE_DESIGN.md) before applying migrations. The initial historical migration contains retired video-plan seed data. Current business pricing is pending approval.

[Requirements](docs/PRODUCT_REQUIREMENTS.md) · [Architecture](docs/ARCHITECTURE.md) · [Roadmap](docs/DEVELOPMENT_ROADMAP.md) · [Implementation status](docs/IMPLEMENTATION_STATUS.md)
