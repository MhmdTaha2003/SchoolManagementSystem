# Database

The schema is owned by EF Core migrations in `src/SchoolManagement.Infrastructure` (none created yet).

This folder is for database assets that sit outside the application code:

- `Scripts/` — hand-written SQL Server scripts that are not migrations (for example deployment,
  maintenance or one-off data-fix scripts), and idempotent migration scripts generated with
  `dotnet ef migrations script --idempotent` for production deployment.

Do not put sample business data here.
