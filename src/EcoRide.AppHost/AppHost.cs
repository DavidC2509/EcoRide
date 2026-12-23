var builder = DistributedApplication.CreateBuilder(args);

// Shared internal gRPC security token injected into both microservices
var grpcApiToken = builder.AddParameter("grpc-api-token", secret: true);

// 1. Relational Database: SQL Server on host port 1435 to avoid collisions with local SQL Server / DAC (1433-1434)
var sqlServer = builder.AddSqlServer("sqlserver", port: 1435)
    .WithLifetime(ContainerLifetime.Persistent);

var ecoRideDb = sqlServer.AddDatabase("ecoridedb");

// 2. State Cache: Redis
var redis = builder.AddRedis("redis")
    .WithLifetime(ContainerLifetime.Persistent);

// 3. NoSQL Telemetry Database: MongoDB (Database-per-Microservice)
var mongoDb = builder.AddMongoDB("mongodb")
    .WithLifetime(ContainerLifetime.Persistent);

var fleetAnalyticsDb = mongoDb.AddDatabase("fleetanalyticsdb");

// 4. Microservice B: Fleet Analytics (NoSQL MongoDB + Secure gRPC Server + Semantic Kernel AI)
var fleetAnalytics = builder.AddProject<Projects.EcoRide_FleetAnalytics>("fleetanalytics")
    .WithReference(fleetAnalyticsDb)
    .WaitFor(fleetAnalyticsDb)
    .WithEnvironment("GrpcSecurity__ApiToken", grpcApiToken);

// 5. Microservice A: Trip Service (Minimal API + DDD + CQRS EF Core/Dapper + gRPC Client)
builder.AddProject<Projects.EcoRide_Api>("ecoride-api")
    .WithExternalHttpEndpoints()
    .WithReference(ecoRideDb)
    .WaitFor(ecoRideDb)
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(fleetAnalytics)
    .WaitFor(fleetAnalytics)
    .WithEnvironment("GrpcSecurity__ApiToken", grpcApiToken)
    .WithEnvironment("Services__FleetAnalytics__GrpcUrl", fleetAnalytics.GetEndpoint("https"));

builder.Build().Run();
