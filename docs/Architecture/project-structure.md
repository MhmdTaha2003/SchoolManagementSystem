# Project Structure

Empty folders contain a `.gitkeep` file so they are kept in source control.

## Root

| Item | Purpose |
|------|---------|
| `SchoolManagementSystem.sln` | Solution file, with `src` and `tests` solution folders. Classic `.sln` format for compatibility with all Visual Studio 2022 versions and Rider. |
| `global.json` | Pins the .NET SDK band (10.0.100, roll forward to the latest installed major version, so SDK 11 can build `net10.0`). |
| `Directory.Build.props` | Shared MSBuild settings: `net10.0`, nullable reference types, implicit usings. |
| `Directory.Packages.props` | Central package management: every NuGet version is defined once. |
| `.gitignore` | Standard .NET ignore list plus local secrets and frontend build output. |
| `README.md` | How to build, test and run. |

## src/SchoolManagement.Domain

| Folder | Purpose |
|--------|---------|
| `Common/` | Shared abstractions: `BaseEntity`, `BaseAuditableEntity`, `DomainException`, internal `Guard`, shared enums (`PublicationStatus`, `UserRole`). |
| `<Feature>/Entities`, `<Feature>/Enums` | Domain v1.0, organised by feature: `Academic`, `Students`, `Teachers`, `Attendance`, `Assessment`, `Assignments`, `Learning`, `Files`, `Scheduling`, `Communication`, `Notifications`, `Website`. See [domain-design.md](../domain-design.md). |
| `ValueObjects/` | Immutable, value-compared types (none needed so far). |

The earlier flat `Entities/` and `Enums/` placeholder folders were replaced by the per-feature layout.

`DomainEvents/` was **not** created: no current requirement needs in-process domain events, and
adding the folder would suggest a pattern that is not in use. It can be added when a module needs it
(for example, raising a notification when a mark is published).

## src/SchoolManagement.Application

| Folder | Purpose |
|--------|---------|
| `DependencyInjection.cs` | `AddApplication()` registration method. |
| `Common/` | Cross-cutting application types (result/error types, paging, exceptions). |
| `DTOs/` | Request and response models exchanged with the API. |
| `Interfaces/Persistence/` | Repository interfaces (and a unit-of-work interface if approved). |
| `Interfaces/Services/` | Contracts for technical services implemented by Infrastructure (file storage, email, current user, date/time). |
| `Services/` | Application services implementing use cases. |
| `Validators/` | Input validation for DTOs. |
| `Mapping/` | Entity ↔ DTO mapping (hand-written; no mapping library). |

Deviation: a separate `UseCases/` folder was **not** created, because `Services/` already holds
use-case logic and having both would split the same responsibility in two places. As modules grow,
each folder can be organised by feature (e.g. `Services/Students/`, `DTOs/Students/`).

Deviation: `DependencyInjection` is a single file at the project root instead of a folder, because
one class does not justify a folder. The same applies to Infrastructure.

## src/SchoolManagement.Infrastructure

| Folder | Purpose |
|--------|---------|
| `DependencyInjection.cs` | `AddInfrastructure()`: DbContext, repositories, Identity, external services. |
| `Data/Context/ApplicationDbContext.cs` | The single EF Core context for the school database. No DbSets yet. Applies all configurations in this assembly automatically. |
| `Data/Configurations/` | `IEntityTypeConfiguration<T>` classes (table names, keys, indexes, relationships). |
| `Data/Repositories/` | Implementations of the Application repository interfaces. |
| `Data/Migrations/` | EF Core Code First migrations. None generated yet. |
| `Data/Seed/` | Initial and reference data seeding (e.g. the Admin/Teacher/Student roles). None yet. |
| `Identity/` | ASP.NET Core Identity integration (user type, role seeding for Admin/Teacher/Student, token services). |
| `ExternalServices/` | Adapters for outside systems (email, SMS, file storage for message attachments). |
| `Services/` | Other technical service implementations (e.g. date/time, current user). |

## src/SchoolManagement.API

| Folder | Purpose |
|--------|---------|
| `Program.cs` | Composition root: calls `AddPresentation()`, `AddApplication()`, `AddInfrastructure()` and maps endpoints. |
| `Controllers/` | Thin controllers that delegate to Application services. None yet. |
| `Middleware/` | Custom middleware (e.g. request correlation, exception-to-ProblemDetails mapping). None yet; built-in `UseExceptionHandler` + ProblemDetails is used. |
| `Extensions/` | Service and pipeline registration extensions. Contains `AddPresentation()`. |
| `Configuration/` | Strongly-typed options classes bound from `appsettings.json` (e.g. JWT, file upload limits). |
| `appsettings*.json` | Configuration; `ConnectionStrings:DefaultConnection` targets SQL Server. |
| `SchoolManagement.API.http` | Request file for manual testing (`/health`). |

A `Filters/` folder was not created; it is only needed if action filters are introduced.

The only endpoint is `GET /health` (built-in ASP.NET Core health checks, no database probe).

## tests

| Project | References | Current tests |
|---------|------------|---------------|
| `SchoolManagement.Domain.Tests` | Domain | Layer rule: Domain references no other layer, EF Core, ASP.NET Core or SqlClient. |
| `SchoolManagement.Application.Tests` | Application, Domain | Layer rule: Application references no Infrastructure, API, EF Core, ASP.NET Core or SqlClient. |
| `SchoolManagement.API.Tests` | API | Startup: the host builds and `GET /health` returns 200 (uses `WebApplicationFactory`). |

No business tests exist because no business features exist.

## frontend/school-management-web

Placeholder only. The framework will be scaffolded after it is approved.

## docs

| Folder | Content |
|--------|---------|
| `Architecture/` | This file and the architecture overview. |
| `Requirements/` | Reference to the requirements baseline. |
| `Project-Status/` | What is done, what remains, open decisions. |
