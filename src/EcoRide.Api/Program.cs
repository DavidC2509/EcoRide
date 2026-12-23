using EcoRide.Api.Endpoints;
using EcoRide.Application;
using EcoRide.Infrastructure;
using EcoRide.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Register Onion Architecture Layers
builder.Services.AddEcoRideApplication();
builder.Services.AddEcoRideInfrastructure(builder.Configuration);

// Configure Redis distributed cache if provisioned by Aspire
string? redisConnection = builder.Configuration.GetConnectionString("redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "EcoRide:";
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}

// Configure Swagger / OpenAPI for Minimal APIs
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "EcoRide Trip Service API",
        Version = "v1",
        Description = "Minimal API microservice implementing DDD, CQRS (EF Core + Dapper), and secure gRPC integration with FleetAnalytics."
    });
});

WebApplication app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Automatically apply EF Core migrations on local Aspire SQL Server container startup
    using IServiceScope scope = app.Services.CreateScope();
    EcoRideDbContext? dbContext = scope.ServiceProvider.GetService<EcoRideDbContext>();
    if (dbContext is not null)
    {
        try
        {
            await dbContext.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Could not apply EF Core migrations automatically on startup.");
        }
    }
}

app.UseHttpsRedirection();

// Map Lightweight Minimal APIs (Step 3)
app.MapTripEndpoints();

app.Run();
