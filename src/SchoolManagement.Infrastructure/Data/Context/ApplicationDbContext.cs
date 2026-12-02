using Microsoft.EntityFrameworkCore;

namespace SchoolManagement.Infrastructure.Data.Context;

/// <summary>
/// The single EF Core context for the school's SQL Server database.
/// No DbSets yet: entities are added module by module. Entity configurations
/// live in Data/Configurations and are picked up automatically.
/// </summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.EnableSensitiveDataLogging();
    }
}
