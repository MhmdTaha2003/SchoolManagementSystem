# Project Status

_Last updated: 2026-11-29_

## Phase: Foundation (complete, awaiting approval)

### Done
- Solution `SchoolManagementSystem.sln` with four source projects and three test projects.
- Project references follow Clean Architecture; no circular references.
- Shared build settings (`Directory.Build.props`) and central package versions (`Directory.Packages.props`).
- Layer folders prepared in Domain, Application, Infrastructure and API.
- `BaseEntity` (Guid Id) in Domain.
- `AddApplication()` and `AddInfrastructure()` registration methods; `Program.cs` uses only these plus `AddPresentation()`.
- Empty `ApplicationDbContext` registered for SQL Server via `ConnectionStrings:DefaultConnection`.
- Minimal API startup with `GET /health`.
- Tests: layer dependency rules for Domain and Application; API startup smoke test.
- Documentation: README, architecture overview, project structure, requirements reference, this status file.

### Verified
- `dotnet restore`, `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: 12 passed, 0 failed.
- API starts and `GET /health` returns 200.

### Not done (by design)
- No business entities, DbSets, migrations, endpoints or sample data.
- ASP.NET Core Identity not wired (pending decisions below).
- No frontend scaffold (framework pending approval).

## Change log

### 2026-11-29 – Database folder refactor
- Database organisation moved into `src/SchoolManagement.Infrastructure/Data`; the root database
  folder was removed (it held only a README and an empty `Scripts/` folder).
- `ApplicationDbContext` moved to `Data/Context/ApplicationDbContext.cs`, namespace
  `SchoolManagement.Infrastructure.Data.Context`; `DependencyInjection.cs` updated to match.
- Added empty `Data/Migrations/` (EF Core Code First migrations) and `Data/Seed/` (initial/reference data).
- `global.json` roll-forward changed from `latestFeature` to `latestMajor` so the installed SDK 11
  can build the `net10.0` projects. The target framework stays `net10.0`.
- README and architecture docs updated to the new structure.
- No packages, entities, migrations, SQL scripts or project references were added or changed.

## Decisions awaiting approval
1. **Entity key type**: `Guid` proposed in `BaseEntity` (alternative: `int` identity).
2. **Identity integration**: proposed `ApplicationUser : IdentityUser<Guid>` with roles Admin/Teacher/Student,
   and `ApplicationDbContext` deriving from `IdentityDbContext` so there is one database and one context.
   Adds package `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.
3. **API authentication style**: JWT bearer tokens (fits a separate SPA/mobile frontend) vs. cookie
   authentication (simpler if the frontend is served from the same origin).
4. **Frontend framework**: Angular, React (Vite + TypeScript), or Blazor WebAssembly.
5. **Migrations tooling**: add `Microsoft.EntityFrameworkCore.Design` (to API or Infrastructure) when the first migration is created.
6. **API documentation**: add `Microsoft.AspNetCore.OpenApi` for an OpenAPI document once endpoints exist.

## Next step
Implement the first business module after approval. Suggested order: Identity & roles →
Academic structure (academic years, semesters, grades, sections, subjects) → Students and teachers.
