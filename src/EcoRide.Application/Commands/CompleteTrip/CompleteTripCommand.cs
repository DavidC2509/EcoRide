using MediatR;

namespace EcoRide.Application.Commands.CompleteTrip;

public sealed record CompleteTripCommand(
    Guid TripId,
    double EndLatitude,
    double EndLongitude,
    double FinalBatteryLevel) : IRequest<CompleteTripResponse>;

public sealed record CompleteTripResponse(
    Guid TripId,
    string ScooterId,
    string Status,
    double DistanceKm,
    decimal TotalCost,
    double FinalBatteryLevel,
    bool VehicleLocked,
    string? FleetStatusMessage,
    string? AiDiagnosticReport);
