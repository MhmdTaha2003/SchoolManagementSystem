# AGENTS.md — guidance for AI agents

Read [README.md](README.md), [docs/Architecture/](docs/Architecture/) and
[docs/domain-design.md](docs/domain-design.md) before changing code.

## Layering
API → Application → Domain; Infrastructure → Application → Domain. **Domain references nothing** (no EF Core, ASP.NET
Core, Identity or NuGet packages); tests in `DomainLayerDependencyTests` enforce it. Do not add repositories, DbContext,
EF configurations, DTOs or services to Domain.

## Domain conventions (v1.0)
- Folders are by feature: `Domain/<Feature>/Entities` and `Domain/<Feature>/Enums`; namespaces follow folders.
- Entities derive from `BaseEntity` (Guid `Id`) or `BaseAuditableEntity` (adds `CreatedAt`). All keys and user ids are
  `Guid` (approved Identity decision: `IdentityUser<Guid>`), even where the original spec said "string".
- Properties have private setters; create through static factories (`Create`, `Enroll`, `Register`, …) and change state
  through domain methods. Each class has a private parameterless constructor for EF Core materialisation.
- Collections are private lists exposed as `IReadOnlyCollection<T>`. Child entities have `internal` constructors and are
  changed only through their aggregate root.
- Aggregates reference other aggregates **by Id only**. When a rule needs another aggregate's state, the factory/method
  takes the already-loaded objects as parameters (e.g. `TeacherAssignment.CreateSubjectTeacher(teacherId, section, gradeSubject)`)
  so Domain never queries. Rules that need *sets* of records (uniqueness, "only one active") are Application/database rules.
- No clock access in Domain: methods take `DateTimeOffset now`/`createdAt`. Dates are `DateOnly`, times `TimeOnly`, marks `decimal`.
- Invalid operations throw `DomainException` via the internal `Guard` helper.
- `System.DayOfWeek` is used for timetable days (a custom enum would clash with it).
- Do not claim a rule is "enforced by Domain" in docs unless the entity really enforces it; list the rest in
  `docs/domain-design.md` under "Needs Application/database enforcement".

## Build and test
```
dotnet build
dotnet test
```
