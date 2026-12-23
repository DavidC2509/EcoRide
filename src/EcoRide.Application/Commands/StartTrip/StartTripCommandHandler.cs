using EcoRide.Domain.Entities;
using EcoRide.Domain.Factories;
using EcoRide.Domain.Repositories;
using EcoRide.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EcoRide.Application.Commands.StartTrip;

public sealed class StartTripCommandHandler : IRequestHandler<StartTripCommand, StartTripResponse>
{
    private readonly ITripRepository _tripRepository;
    private readonly ILogger<StartTripCommandHandler> _logger;

    public StartTripCommandHandler(
        ITripRepository tripRepository,
        ILogger<StartTripCommandHandler> logger)
    {
        _tripRepository = tripRepository;
        _logger = logger;
    }

    public async Task<StartTripResponse> Handle(StartTripCommand request, CancellationToken cancellationToken)
    {
        Location startLocation = Location.Create(request.StartLatitude, request.StartLongitude);
        Trip trip = TripFactory.CreateAndStart(
            request.RiderId,
            request.ScooterId,
            startLocation,
            request.InitialBatteryLevel);

        await _tripRepository.AddAsync(trip, cancellationToken);
        await _tripRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Trip {TripId} started for Rider {RiderId} on Scooter {ScooterId} at {StartLocation}.",
            trip.Id, trip.RiderId, trip.ScooterId, trip.StartLocation);

        return new StartTripResponse(
            trip.Id,
            trip.RiderId,
            trip.ScooterId,
            trip.Status.ToString(),
            trip.StartedAt!.Value);
    }
}
