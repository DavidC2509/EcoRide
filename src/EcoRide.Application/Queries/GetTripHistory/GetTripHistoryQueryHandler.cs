using System.Data;
using Dapper;
using EcoRide.Application.Abstractions;
using MediatR;

namespace EcoRide.Application.Queries.GetTripHistory;

/// <summary>
/// CQRS Read Path: Bypasses EF Core and queries SQL Server directly using Dapper for maximum read throughput.
/// </summary>
public sealed class GetTripHistoryQueryHandler : IRequestHandler<GetTripHistoryQuery, IReadOnlyList<TripHistoryDto>>
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public GetTripHistoryQueryHandler(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<TripHistoryDto>> Handle(
        GetTripHistoryQuery request,
        CancellationToken cancellationToken)
    {
        int safeLimit = Math.Clamp(request.Limit, 1, 200);

        const string sql = """
            SELECT TOP (@Limit)
                Id,
                RiderId,
                ScooterId,
                StartLatitude,
                StartLongitude,
                EndLatitude,
                EndLongitude,
                CreatedAt,
                StartedAt,
                EndedAt,
                Status,
                InitialBatteryLevel,
                FinalBatteryLevel,
                DistanceKm,
                TotalCost
            FROM Trips
            WHERE (@RiderId IS NULL OR RiderId = @RiderId)
            ORDER BY CreatedAt DESC
            """;

        using IDbConnection connection = _connectionFactory.CreateConnection();
        CommandDefinition command = new(
            sql,
            new { Limit = safeLimit, request.RiderId },
            cancellationToken: cancellationToken);

        IEnumerable<TripHistoryDto> rows = await connection.QueryAsync<TripHistoryDto>(command);
        return rows.AsList();
    }
}
