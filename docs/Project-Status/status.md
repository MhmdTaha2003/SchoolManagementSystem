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

### 2026-12-02 – Domain layer v1.0
- Implemented all domain modules (Academic, Students, Teachers, Attendance, Assessment, Assignments, Learning, Files,
  Scheduling, Communication, Notifications, Website) as feature folders; replaced the flat `Entities/`/`Enums/` placeholders.
- Added `BaseAuditableEntity`, `DomainException`, internal `Guard`, shared `PublicationStatus` and `UserRole`.
- 95 Domain unit tests added. Details, rule placement and open items: [domain-design.md](../domain-design.md).
- User ids are `Guid` (matches the Identity decision below); `System.DayOfWeek` is used for timetable days.
- Added `AGENTS.md` with Domain conventions.

### 2026-11-29 – Database folder refactor
- Database organisation moved into `src/SchoolManagement.Infrastructure/Data`.
- `ApplicationDbContext` moved to `Data/Context/ApplicationDbContext.cs`, namespace
  `SchoolManagement.Infrastructure.Data.Context`; `DependencyInjection.cs` updated to match.
- Added empty `Data/Migrations/` (EF Core Code First migrations) and `Data/Seed/` (initial/reference data).
- `global.json` roll-forward changed from `latestFeature` to `latestMajor` so the installed SDK 11
  can build the `net10.0` projects. The target framework stays `net10.0`.
- README and architecture docs updated to the new structure.
- No packages, entities, migrations, SQL scripts or project references were added or changed.

### 2026-11-29 – Cleanup and decisions
- First git commit of the scaffold.
- Removed the old duplicate `Infrastructure/Data/ApplicationDbContext.cs`; the only context is
  `Data/Context/ApplicationDbContext.cs`.
- Kept the root `Database/` folder for SQL scripts only (`Database/Scripts/`); docs corrected.

## Decisions (approved 2026-11-29)
1. **Entity keys**: `Guid` (as in `BaseEntity`).
2. **Identity**: `ApplicationUser : IdentityUser<Guid>`, roles Admin/Teacher/Student,
   `ApplicationDbContext` derives from `IdentityDbContext` (one database, one context).
3. **Authentication**: JWT bearer access tokens plus refresh tokens stored in the database.
4. **Frontend**: React + Vite + TypeScript in `frontend/school-management-web`.

## Later packages
- `Microsoft.EntityFrameworkCore.Design` when the first migration is created.
- `Microsoft.AspNetCore.OpenApi` once endpoints exist.

## Next step
Identity & roles module (users, roles, JWT login/refresh, role seeding), then the academic
structure (academic years, semesters, grades, sections, subjects), then students and teachers.
