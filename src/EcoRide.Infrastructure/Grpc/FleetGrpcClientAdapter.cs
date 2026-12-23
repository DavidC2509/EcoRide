using EcoRide.Application.Abstractions;
using EcoRide.Contracts.Grpc;
using Microsoft.Extensions.Logging;

namespace EcoRide.Infrastructure.Grpc;

public sealed class FleetGrpcClientAdapter : IFleetGrpcClient
{
    private readonly FleetService.FleetServiceClient _client;
    private readonly ILogger<FleetGrpcClientAdapter> _logger;

    public FleetGrpcClientAdapter(
        FleetService.FleetServiceClient client,
        ILogger<FleetGrpcClientAdapter> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<LockVehicleResult> LockVehicleAsync(
        string scooterId,
        double batteryLevel,
        string reason,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Sending secure gRPC LockVehicle request for Scooter '{ScooterId}' (Battery: {BatteryLevel}%).",
            scooterId, batteryLevel);

        LockVehicleResponse response = await _client.LockVehicleAsync(
            new LockVehicleRequest
            {
                ScooterId = scooterId,
                BatteryLevel = batteryLevel,
                Reason = reason,
                Latitude = latitude,
                Longitude = longitude
            },
            cancellationToken: cancellationToken);

        return new LockVehicleResult(
            response.Locked,
            response.StatusMessage,
            string.IsNullOrWhiteSpace(response.AiDiagnosticReport) ? null : response.AiDiagnosticReport);
    }
}
