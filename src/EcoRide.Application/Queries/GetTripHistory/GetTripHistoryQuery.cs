using MediatR;

namespace EcoRide.Application.Queries.GetTripHistory;

public sealed record GetTripHistoryQuery(
    string? RiderId = null,
    int Limit = 50) : IRequest<IReadOnlyList<TripHistoryDto>>;

public sealed record TripHistoryDto(
    Guid Id,
    string RiderId,
    string ScooterId,
    double StartLatitude,
    double StartLongitude,
    double? EndLatitude,
    double? EndLongitude,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndedAt,
    int Status,
    double InitialBatteryLevel,
    double? FinalBatteryLevel,
    double DistanceKm,
    decimal? TotalCost);
