using Microsoft.Extensions.DependencyInjection;

namespace SchoolManagement.Application;

/// <summary>
/// Registers Application-layer services (application services, validators, mappers).
/// Each module adds its own registrations here, so Program.cs never lists them one by one.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Module registrations are added here as modules are implemented.
        return services;
    }
}
