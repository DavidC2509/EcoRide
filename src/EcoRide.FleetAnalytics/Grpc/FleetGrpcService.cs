using EcoRide.Contracts.Grpc;
using EcoRide.FleetAnalytics.AI;
using EcoRide.FleetAnalytics.Models;
using EcoRide.FleetAnalytics.Persistence;
using Grpc.Core;

namespace EcoRide.FleetAnalytics.Grpc;

/// <summary>
/// gRPC Server implementation for FleetService defined in fleet.proto.
/// </summary>
public sealed class FleetGrpcService : FleetService.FleetServiceBase
{
    private readonly IMongoTelemetryRepository _telemetryRepository;
    private readonly IFleetAiDiagnosticService _aiDiagnosticService;
    private readonly ILogger<FleetGrpcService> _logger;

    public FleetGrpcService(
        IMongoTelemetryRepository telemetryRepository,
        IFleetAiDiagnosticService aiDiagnosticService,
        ILogger<FleetGrpcService> logger)
    {
        _telemetryRepository = telemetryRepository;
        _aiDiagnosticService = aiDiagnosticService;
        _logger = logger;
    }

    public override async Task<LockVehicleResponse> LockVehicle(
        LockVehicleRequest request,
        ServerCallContext context)
    {
        // Persist the critical alert telemetry snapshot into MongoDB
        await _telemetryRepository.AddTelemetryAsync(new ScooterTelemetryDocument
        {
            ScooterId = request.ScooterId,
            BatteryLevel = request.BatteryLevel,
            Voltage = Math.Round(30.0 + (request.BatteryLevel * 0.12), 2),
            GForce = request.BatteryLevel < 10.0 ? 2.4 : 1.0,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            TimestampUtc = DateTime.UtcNow,
            Notes = request.Reason
        }, context.CancellationToken);

        // Generate Semantic Kernel predictive maintenance diagnosis
        string aiReport = await _aiDiagnosticService.GeneratePredictiveDiagnosisAsync(
            request.ScooterId,
            context.CancellationToken);

        // Lock vehicle in MongoDB
        await _telemetryRepository.LockVehicleAsync(
            request.ScooterId,
            request.BatteryLevel,
            request.Reason,
            request.Latitude,
            request.Longitude,
            aiReport,
            context.CancellationToken);

        _logger.LogInformation(
            "Vehicle '{ScooterId}' locked in MongoDB due to {Reason}.",
            request.ScooterId,
            request.Reason);

        return new LockVehicleResponse
        {
            Locked = true,
            StatusMessage = $"Vehicle '{request.ScooterId}' locked in MongoDB due to {request.Reason}.",
            AiDiagnosticReport = aiReport
        };
    }

    public override async Task<TelemetryResponse> ReportTelemetry(
        TelemetryRequest request,
        ServerCallContext context)
    {
        DateTime timestamp = DateTime.TryParse(request.TimestampUtc, out DateTime parsed)
            ? parsed.ToUniversalTime()
            : DateTime.UtcNow;

        string id = await _telemetryRepository.AddTelemetryAsync(new ScooterTelemetryDocument
        {
            ScooterId = request.ScooterId,
            BatteryLevel = request.BatteryLevel,
            Voltage = request.Voltage,
            GForce = request.GForce,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            TimestampUtc = timestamp
        }, context.CancellationToken);

        return new TelemetryResponse
        {
            Accepted = true,
            TelemetryId = id
        };
    }
}
