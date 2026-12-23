using EcoRide.Application.Abstractions;
using EcoRide.Contracts.Grpc;
using EcoRide.Domain.Repositories;
using EcoRide.Infrastructure.Grpc;
using EcoRide.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EcoRide.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddEcoRideInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("ecoridedb");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<EcoRideDbContext>(options =>
                options.UseSqlServer(connectionString));
        }

        services.AddScoped<ITripRepository, TripRepository>();
        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<AuthMetadataInterceptor>();

        // Configure typed gRPC client pointing to FleetAnalytics (resolved via Aspire Service Discovery or config)
        string fleetAddress = configuration["Services:FleetAnalytics:GrpcUrl"]
            ?? "https://fleetanalytics";

        services.AddGrpcClient<FleetService.FleetServiceClient>(options =>
            {
                options.Address = new Uri(fleetAddress);
            })
            .AddInterceptor<AuthMetadataInterceptor>();

        services.AddScoped<IFleetGrpcClient, FleetGrpcClientAdapter>();

        return services;
    }
}
