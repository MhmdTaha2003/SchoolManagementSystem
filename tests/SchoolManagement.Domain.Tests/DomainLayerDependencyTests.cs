using System.Reflection;
using SchoolManagement.Domain.Common;

namespace SchoolManagement.Domain.Tests;

/// <summary>
/// Guards the Clean Architecture rule: Domain depends on nothing outside the .NET base library.
/// </summary>
public class DomainLayerDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(BaseEntity).Assembly;

    [Theory]
    [InlineData("SchoolManagement.Application")]
    [InlineData("SchoolManagement.Infrastructure")]
    [InlineData("SchoolManagement.API")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Data.SqlClient")]
    public void Domain_does_not_reference_forbidden_assembly(string forbiddenPrefix)
    {
        var offending = DomainAssembly.GetReferencedAssemblies()
            .Where(a => a.Name!.StartsWith(forbiddenPrefix, StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToList();

        Assert.Empty(offending);
    }
}
