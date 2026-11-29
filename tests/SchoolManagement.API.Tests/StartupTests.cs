using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SchoolManagement.API.Tests;

/// <summary>
/// Verifies the API host builds its DI container and serves requests.
/// The /health endpoint has no database check, so no SQL Server is needed.
/// </summary>
public class StartupTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Health_endpoint_returns_ok()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
