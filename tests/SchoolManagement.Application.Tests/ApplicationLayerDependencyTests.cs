using System.Reflection;

namespace SchoolManagement.Application.Tests;

/// <summary>
/// Guards the Clean Architecture rule: Application depends on Domain only, never on
/// Infrastructure, API, EF Core or SQL Server.
/// </summary>
public class ApplicationLayerDependencyTests
{
    private static readonly Assembly ApplicationAssembly = typeof(DependencyInjection).Assembly;

    [Theory]
    [InlineData("SchoolManagement.Infrastructure")]
    [InlineData("SchoolManagement.API")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Data.SqlClient")]
    public void Application_does_not_reference_forbidden_assembly(string forbiddenPrefix)
    {
        var offending = ApplicationAssembly.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith(forbiddenPrefix, StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToList();

        Assert.Empty(offending);
    }
}
