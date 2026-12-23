using EcoRide.FleetAnalytics.Models;
using MongoDB.Driver;

namespace EcoRide.FleetAnalytics.Persistence;

public interface IMongoTelemetryRepository
{
    Task<string> AddTelemetryAsync(ScooterTelemetryDocument document, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScooterTelemetryDocument>> GetTelemetryHistoryAsync(string scooterId, int limit = 50, CancellationToken cancellationToken = default);
    Task<ScooterStatusDocument> LockVehicleAsync(
        string scooterId,
        double batteryLevel,
        string reason,
        double latitude,
        double longitude,
        string? aiDiagnosticReport,
        CancellationToken cancellationToken = default);
    Task<ScooterStatusDocument?> GetVehicleStatusAsync(string scooterId, CancellationToken cancellationToken = default);
}

public sealed class MongoTelemetryRepository : IMongoTelemetryRepository
{
    private readonly IMongoCollection<ScooterTelemetryDocument> _telemetryCollection;
    private readonly IMongoCollection<ScooterStatusDocument> _statusCollection;

    public MongoTelemetryRepository(IMongoDatabase database)
    {
        _telemetryCollection = database.GetCollection<ScooterTelemetryDocument>("scooter_telemetry");
        _statusCollection = database.GetCollection<ScooterStatusDocument>("scooter_status");
    }

    public async Task<string> AddTelemetryAsync(
        ScooterTelemetryDocument document,
        CancellationToken cancellationToken = default)
    {
        await _telemetryCollection.InsertOneAsync(document, cancellationToken: cancellationToken);
        return document.Id ?? string.Empty;
    }

    public async Task<IReadOnlyList<ScooterTelemetryDocument>> GetTelemetryHistoryAsync(
        string scooterId,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        return await _telemetryCollection
            .Find(t => t.ScooterId == scooterId)
            .SortByDescending(t => t.TimestampUtc)
            .Limit(Math.Clamp(limit, 1, 200))
            .ToListAsync(cancellationToken);
    }

    public async Task<ScooterStatusDocument> LockVehicleAsync(
        string scooterId,
        double batteryLevel,
        string reason,
        double latitude,
        double longitude,
        string? aiDiagnosticReport,
        CancellationToken cancellationToken = default)
    {
        ScooterStatusDocument status = new()
        {
            ScooterId = scooterId,
            IsLocked = true,
            LockReason = reason,
            LastBatteryLevel = batteryLevel,
            LastLatitude = latitude,
            LastLongitude = longitude,
            UpdatedAtUtc = DateTime.UtcNow,
            LastAiReport = aiDiagnosticReport
        };

        await _statusCollection.ReplaceOneAsync(
            s => s.ScooterId == scooterId,
            status,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

        return status;
    }

    public async Task<ScooterStatusDocument?> GetVehicleStatusAsync(
        string scooterId,
        CancellationToken cancellationToken = default)
    {
        return await _statusCollection
            .Find(s => s.ScooterId == scooterId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
