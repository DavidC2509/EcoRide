using EcoRide.Application.Abstractions;
using EcoRide.Domain.Entities;
using EcoRide.Domain.Exceptions;
using EcoRide.Domain.Repositories;
using EcoRide.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EcoRide.Application.Commands.CompleteTrip;

public sealed class CompleteTripCommandHandler : IRequestHandler<CompleteTripCommand, CompleteTripResponse>
{
    private readonly ITripRepository _tripRepository;
    private readonly IFleetGrpcClient _fleetGrpcClient;
    private readonly ILogger<CompleteTripCommandHandler> _logger;

    public CompleteTripCommandHandler(
        ITripRepository tripRepository,
        IFleetGrpcClient fleetGrpcClient,
        ILogger<CompleteTripCommandHandler> logger)
    {
        _tripRepository = tripRepository;
        _fleetGrpcClient = fleetGrpcClient;
        _logger = logger;
    }

    public async Task<CompleteTripResponse> Handle(CompleteTripCommand request, CancellationToken cancellationToken)
    {
        Trip trip = await _tripRepository.GetByIdAsync(request.TripId, cancellationToken)
            ?? throw new DomainException($"Trip '{request.TripId}' was not found.");

        Location endLocation = Location.Create(request.EndLatitude, request.EndLongitude);
        trip.Complete(endLocation, request.FinalBatteryLevel);

        await _tripRepository.UpdateAsync(trip, cancellationToken);
        await _tripRepository.SaveChangesAsync(cancellationToken);

        bool vehicleLocked = false;
        string? fleetStatusMessage = null;
        string? aiDiagnosticReport = null;

        if (trip.HasCriticalBatteryAlert())
        {
            _logger.LogWarning(
                "Critical battery alert ({BatteryLevel}%) detected on Scooter {ScooterId} for Trip {TripId}. Invoking FleetAnalytics gRPC LockVehicle.",
                request.FinalBatteryLevel, trip.ScooterId, trip.Id);

            LockVehicleResult lockResult = await _fleetGrpcClient.LockVehicleAsync(
                trip.ScooterId,
                request.FinalBatteryLevel,
                $"Battery alert (< {Trip.CriticalBatteryThreshold}%)",
                endLocation.Latitude,
                endLocation.Longitude,
                cancellationToken);

            vehicleLocked = lockResult.Locked;
            fleetStatusMessage = lockResult.StatusMessage;
            aiDiagnosticReport = lockResult.AiDiagnosticReport;
        }

        return new CompleteTripResponse(
            trip.Id,
            trip.ScooterId,
            trip.Status.ToString(),
            trip.DistanceKm,
            trip.TotalCost ?? 0m,
            request.FinalBatteryLevel,
            vehicleLocked,
            fleetStatusMessage,
            aiDiagnosticReport);
    }
}
