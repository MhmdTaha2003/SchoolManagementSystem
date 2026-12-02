# School Management System

Backend foundation for a School Management System for a single school (Grades 1–10, multiple
sections per grade, two semesters per academic year, one SQL Server database).

This repository contains the architectural foundation and the **Domain layer v1.0**
([docs/domain-design.md](docs/domain-design.md)). Application, Infrastructure (EF mappings, migrations) and API
features have not been implemented yet. See [docs/Project-Status/status.md](docs/Project-Status/status.md).

## Technology

| Concern        | Choice                                   |
|----------------|------------------------------------------|
| Runtime        | .NET 10 (LTS), C#                        |
| API            | ASP.NET Core Web API (controllers)       |
| Persistence    | Entity Framework Core 10 + SQL Server    |
| Authentication | ASP.NET Core Identity (planned, not yet wired) |
| Tests          | xUnit                                    |
| Frontend       | Not chosen yet (`frontend/` is a placeholder) |

## Solution layout

```
SchoolManagementSystem/
├── src/
│   ├── SchoolManagement.Domain/          Core domain model, no dependencies
│   ├── SchoolManagement.Application/     Use-case services, DTOs, repository interfaces
│   ├── SchoolManagement.Infrastructure/  EF Core, SQL Server, Identity, external services
│   └── SchoolManagement.API/             ASP.NET Core Web API (presentation)
├── tests/
│   ├── SchoolManagement.Domain.Tests/
│   ├── SchoolManagement.Application.Tests/
│   └── SchoolManagement.API.Tests/
├── frontend/school-management-web/       Placeholder until the framework is approved
└── docs/                                 Architecture, requirements, project status
```

The database schema is EF Core Code First. Everything database-related lives in
`src/SchoolManagement.Infrastructure/Data` (`Context/`, `Configurations/`, `Repositories/`,
`Migrations/`, `Seed/`). The root `Database/Scripts/` folder is only for hand-written SQL
scripts and generated idempotent migration scripts. Migrations go in
`src/SchoolManagement.Infrastructure/Data/Migrations` and are generated later with:

```bash
dotnet ef migrations add <Name> --project src/SchoolManagement.Infrastructure --startup-project src/SchoolManagement.API --output-dir Data/Migrations
```

This needs the `dotnet-ef` tool and the `Microsoft.EntityFrameworkCore.Design` package, which are
not added yet.

Request flow: `API Controller → Application Service → Repository Interface → Infrastructure Repository → Database`.

Details: [architecture overview](docs/Architecture/architecture-overview.md) ·
[project structure](docs/Architecture/project-structure.md).

## Prerequisites

- .NET SDK 10.0.100 or later (pinned in `global.json` with `latestMajor` roll-forward, so a newer SDK such as 11.x can build the `net10.0` projects)
- SQL Server (LocalDB, Developer/Express edition, or a container) — only needed once the first
  module adds a DbSet and migrations. The API currently starts without a reachable database.

## Running

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/SchoolManagement.API --launch-profile http
# then: GET http://localhost:5202/health  ->  200 "Healthy"
```

The connection string lives in `src/SchoolManagement.API/appsettings.json` under
`ConnectionStrings:DefaultConnection`. For local overrides with credentials, use user secrets
rather than committing them:

```bash
dotnet user-secrets init --project src/SchoolManagement.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>" --project src/SchoolManagement.API
```

## Conventions

- Shared build settings: `Directory.Build.props` (target framework, nullable, implicit usings).
- NuGet versions: declared once in `Directory.Packages.props` (central package management).
- Each layer registers its own services via `AddApplication()` / `AddInfrastructure()`;
  `Program.cs` never registers individual services or repositories.
