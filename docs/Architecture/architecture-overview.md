# Architecture Overview

The solution follows Clean Architecture: business rules sit at the centre and every
dependency points inward toward them.

## Layers

```
        ┌──────────────────────────────────────┐
        │            SchoolManagement.API       │  presentation / composition root
        └───────────────┬──────────────┬────────┘
                        │              │ (startup registration only)
                        ▼              ▼
┌──────────────────────────────┐   ┌──────────────────────────────────┐
│  SchoolManagement.Application │◄──│  SchoolManagement.Infrastructure  │
└───────────────┬──────────────┘   └──────────────┬───────────────────┘
                │                                  │
                ▼                                  ▼
        ┌──────────────────────────────────────────────┐
        │              SchoolManagement.Domain          │  no dependencies
        └──────────────────────────────────────────────┘
```

| Project        | References                 | NuGet packages                                        |
|----------------|----------------------------|-------------------------------------------------------|
| Domain         | none                       | none                                                  |
| Application    | Domain                     | Microsoft.Extensions.DependencyInjection.Abstractions |
| Infrastructure | Application, Domain        | Microsoft.EntityFrameworkCore.SqlServer               |
| API            | Application, Infrastructure| none (ASP.NET Core shared framework)                  |

### Domain
Entities, enums, value objects and domain rules. It must not depend on Application,
Infrastructure, API, EF Core, SQL Server or any third-party library. Entities are plain C# classes;
persistence mapping is done from the outside with EF Core `IEntityTypeConfiguration<T>` classes in
Infrastructure, so no attributes or EF types leak into the Domain.

### Application
Use-case orchestration. Contains application services, DTOs, validators, mapping, and the
**interfaces** the application needs from the outside world: repository interfaces
(`Interfaces/Persistence`) and technical service interfaces such as file storage, email,
current user or clock (`Interfaces/Services`). It depends on Domain only and never on EF Core,
`IQueryable` providers or SQL Server.

### Infrastructure
Implements the Application interfaces. Owns `ApplicationDbContext` (`Data/Context`), EF Core entity
configurations (`Data/Configurations`), repository implementations (`Data/Repositories`), EF Core
Code First migrations (`Data/Migrations`, none yet), data seeding (`Data/Seed`, none yet),
ASP.NET Core Identity integration (future) and adapters for external services (file storage, email,
etc.). All database-specific code stays here. The root `Database/Scripts/` folder holds only
hand-written SQL scripts and generated idempotent migration scripts, never application code.

### API
The presentation layer. Controllers accept HTTP requests, call an Application service, and return
the result. Controllers contain no business logic and do not use Infrastructure types. The API
references Infrastructure **only** so that `Program.cs` (the composition root) can call
`AddInfrastructure()`; this is the standard Clean Architecture compromise for a single deployable.

## Dependency rules

1. Dependencies point inward: API → Application → Domain; Infrastructure → Application → Domain.
2. Domain references nothing.
3. Application references Domain only; it must not reference Infrastructure, API or EF Core.
4. Repository and service **interfaces** live in Application; **implementations** live in Infrastructure.
5. Controllers depend on Application service interfaces, never on repositories or `DbContext`.
6. No circular project references.

Rules 2 and 3 are enforced by tests (`DomainLayerDependencyTests`, `ApplicationLayerDependencyTests`)
that inspect the compiled assemblies' references, so a violation fails the build pipeline.

## Request flow

```
HTTP request
  → API Controller                       (validate HTTP shape, call service, map result to HTTP)
    → Application Service                (use-case logic, validation, authorization rules)
      → Repository Interface             (defined in Application)
        → Infrastructure Repository      (EF Core implementation)
          → ApplicationDbContext → SQL Server
```

## Dependency injection

Each layer exposes one registration method:

- `SchoolManagement.Application.DependencyInjection.AddApplication(IServiceCollection)`
- `SchoolManagement.Infrastructure.DependencyInjection.AddInfrastructure(IServiceCollection, IConfiguration)`
- `SchoolManagement.API.Extensions.ServiceCollectionExtensions.AddPresentation(IServiceCollection)`

`Program.cs` calls these three methods and nothing else. When a module is added, its services are
registered inside the owning layer's method.

## Deliberately not used (yet)

CQRS, MediatR, event sourcing, microservices, a generic repository, AutoMapper and FluentValidation
are not included. Each can be proposed later if a concrete need appears, with approval first.
Repositories will be specific per aggregate (e.g. `IStudentRepository`) rather than a generic
`IRepository<T>`.
