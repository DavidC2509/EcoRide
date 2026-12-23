using EcoRide.FleetAnalytics.AI;
using EcoRide.FleetAnalytics.Grpc;
using EcoRide.FleetAnalytics.Models;
using EcoRide.FleetAnalytics.Persistence;
using Microsoft.SemanticKernel;
using MongoDB.Driver;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Configure MongoDB (Database-per-Microservice)
string mongoConnectionString = builder.Configuration.GetConnectionString("fleetanalyticsdb")
    ?? builder.Configuration.GetConnectionString("mongodb")
    ?? "mongodb://localhost:27017/fleetanalyticsdb";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
{
    MongoUrl mongoUrl = new(mongoConnectionString);
    string dbName = string.IsNullOrWhiteSpace(mongoUrl.DatabaseName) ? "fleetanalyticsdb" : mongoUrl.DatabaseName;
    return sp.GetRequiredService<IMongoClient>().GetDatabase(dbName);
});
builder.Services.AddScoped<IMongoTelemetryRepository, MongoTelemetryRepository>();

// Configure Semantic Kernel + TelemetryDiagnosticPlugin (Step 9)
builder.Services.AddSingleton<Kernel>(sp =>
{
    IKernelBuilder kernelBuilder = Kernel.CreateBuilder();

    string? openAiApiKey = builder.Configuration["AI:OpenAI:ApiKey"];
    string openAiModel = builder.Configuration["AI:OpenAI:ModelId"] ?? "gpt-4o-mini";
    string? customEndpoint = builder.Configuration["AI:OpenAI:Endpoint"];

    if (!string.IsNullOrWhiteSpace(openAiApiKey))
    {
        if (!string.IsNullOrWhiteSpace(customEndpoint))
        {
            kernelBuilder.AddOpenAIChatCompletion(
                modelId: openAiModel,
                apiKey: openAiApiKey,
                endpoint: new Uri(customEndpoint));
        }
        else
        {
            kernelBuilder.AddOpenAIChatCompletion(
                modelId: openAiModel,
                apiKey: openAiApiKey);
        }
    }

    Kernel kernel = kernelBuilder.Build();
    kernel.Plugins.AddFromType<TelemetryDiagnosticPlugin>("TelemetryDiagnostics");
    return kernel;
});
builder.Services.AddScoped<IFleetAiDiagnosticService, FleetAiDiagnosticService>();

// Configure gRPC Server with Metadata Authentication Interceptor (Step 7 & 8)
builder.Services.AddSingleton<AuthInterceptor>();
builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<AuthInterceptor>();
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "EcoRide Fleet Analytics API", Version = "v1" });
});

WebApplication app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Map gRPC Service
app.MapGrpcService<FleetGrpcService>();

// Minimal APIs for Telemetry Ingestion & AI Diagnostics
RouteGroupBuilder telemetryGroup = app.MapGroup("/telemetry").WithTags("Fleet Telemetry & AI");

telemetryGroup.MapPost("/", async (
    ScooterTelemetryDocument telemetry,
    IMongoTelemetryRepository repo,
    CancellationToken ct) =>
{
    telemetry.TimestampUtc = telemetry.TimestampUtc == default ? DateTime.UtcNow : telemetry.TimestampUtc;
    string id = await repo.AddTelemetryAsync(telemetry, ct);
    return Results.Created($"/telemetry/{telemetry.ScooterId}", new { TelemetryId = id, telemetry.ScooterId });
})
.WithName("IngestTelemetry");

telemetryGroup.MapGet("/{scooterId}", async (
    string scooterId,
    int? limit,
    IMongoTelemetryRepository repo,
    CancellationToken ct) =>
{
    IReadOnlyList<ScooterTelemetryDocument> items = await repo.GetTelemetryHistoryAsync(scooterId, limit ?? 50, ct);
    return Results.Ok(items);
})
.WithName("GetScooterTelemetry");

telemetryGroup.MapGet("/{scooterId}/diagnose", async (
    string scooterId,
    IFleetAiDiagnosticService aiService,
    CancellationToken ct) =>
{
    string report = await aiService.GeneratePredictiveDiagnosisAsync(scooterId, ct);
    return Results.Ok(new { ScooterId = scooterId, DiagnosticReport = report });
})
.WithName("DiagnoseScooterWithAI");

app.MapGet("/vehicles/{scooterId}/status", async (
    string scooterId,
    IMongoTelemetryRepository repo,
    CancellationToken ct) =>
{
    ScooterStatusDocument? status = await repo.GetVehicleStatusAsync(scooterId, ct);
    return status is null ? Results.NotFound(new { Message = $"No status found for scooter '{scooterId}'." }) : Results.Ok(status);
})
.WithTags("Vehicles")
.WithName("GetVehicleStatus");

app.Run();
