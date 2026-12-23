using MediatR;

namespace EcoRide.Application.Commands.StartTrip;

public sealed record StartTripCommand(
    string RiderId,
    string ScooterId,
    double StartLatitude,
    double StartLongitude,
    double InitialBatteryLevel) : IRequest<StartTripResponse>;

public sealed record StartTripResponse(
    Guid TripId,
    string RiderId,
    string ScooterId,
    string Status,
    DateTimeOffset StartedAt);
