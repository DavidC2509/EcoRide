namespace EcoRide.Application.Abstractions;

public sealed record LockVehicleResult(
    bool Locked,
    string StatusMessage,
    string? AiDiagnosticReport);

/// <summary>
/// Port for synchronous, secure gRPC communication with the Fleet Analytics microservice.
/// </summary>
public interface IFleetGrpcClient
{
    Task<LockVehicleResult> LockVehicleAsync(
        string scooterId,
        double batteryLevel,
        string reason,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}
