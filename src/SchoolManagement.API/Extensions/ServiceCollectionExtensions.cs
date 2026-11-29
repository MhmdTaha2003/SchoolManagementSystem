namespace SchoolManagement.API.Extensions;

/// <summary>
/// Presentation-layer registrations (controllers, problem details, health checks).
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddHealthChecks();
        return services;
    }
}
