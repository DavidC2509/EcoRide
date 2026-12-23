using EcoRide.Application.Commands.CompleteTrip;
using EcoRide.Application.Commands.StartTrip;
using EcoRide.Application.Queries.GetTripHistory;
using EcoRide.Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;

namespace EcoRide.Api.Endpoints;

public static class TripEndpoints
{
    public sealed record CompleteTripRequest(
        double EndLatitude,
        double EndLongitude,
        double FinalBatteryLevel);

    public static RouteGroupBuilder MapTripEndpoints(this IEndpointRouteBuilder routes)
    {
        RouteGroupBuilder group = routes.MapGroup("/trips")
            .WithTags("Trips");

        // Command (Write Path - EF Core + Domain Aggregate)
        group.MapPost("/start", async (
            StartTripCommand command,
            ISender sender,
            IDistributedCache cache,
            CancellationToken ct) =>
        {
            try
            {
                StartTripResponse result = await sender.Send(command, ct);

                // Cache active trip scooter state in Redis (best-effort)
                try
                {
                    await cache.SetStringAsync(
                        $"active-trip:{result.ScooterId}",
                        result.TripId.ToString(),
                        new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2) },
                        ct);
                }
                catch
                {
                    // Redis cache failure should not block core trip start
                }

                return Results.Created($"/trips/{result.TripId}", result);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { Error = ex.Message });
            }
        })
        .WithName("StartTrip")
        .WithSummary("Starts a new EcoRide scooter trip (CQRS Command via EF Core).")
        .Produces<StartTripResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest);

        // Command (Write Path + Synchronous Secure gRPC to FleetAnalytics on critical battery < 15%)
        group.MapPost("/{id:guid}/complete", async (
            Guid id,
            CompleteTripRequest request,
            ISender sender,
            IDistributedCache cache,
            CancellationToken ct) =>
        {
            try
            {
                CompleteTripCommand command = new(
                    id,
                    request.EndLatitude,
                    request.EndLongitude,
                    request.FinalBatteryLevel);

                CompleteTripResponse result = await sender.Send(command, ct);

                try
                {
                    await cache.RemoveAsync($"active-trip:{result.ScooterId}", ct);
                }
                catch
                {
                    // Ignore cache eviction error
                }

                return Results.Ok(result);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { Error = ex.Message });
            }
        })
        .WithName("CompleteTrip")
        .WithSummary("Completes an active trip and triggers secure gRPC LockVehicle if battery < 15%.")
        .Produces<CompleteTripResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest);

        // Query (Read Path - Dapper direct SQL)
        group.MapGet("/history", async (
            string? riderId,
            int? limit,
            ISender sender,
            CancellationToken ct) =>
        {
            IReadOnlyList<TripHistoryDto> history = await sender.Send(
                new GetTripHistoryQuery(riderId, limit ?? 50),
                ct);

            return Results.Ok(history);
        })
        .WithName("GetTripHistory")
        .WithSummary("Retrieves trip history directly from SQL Server using Dapper (CQRS Query).")
        .Produces<IReadOnlyList<TripHistoryDto>>(StatusCodes.Status200OK);

        return group;
    }
}
