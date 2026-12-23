using Microsoft.Extensions.DependencyInjection;

namespace EcoRide.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddEcoRideApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
