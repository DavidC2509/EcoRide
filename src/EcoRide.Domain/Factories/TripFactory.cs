using EcoRide.Domain.Entities;
using EcoRide.Domain.ValueObjects;

namespace EcoRide.Domain.Factories;

/// <summary>
/// Factory responsible for instantiating valid <see cref="Trip"/> aggregate roots.
/// </summary>
public static class TripFactory
{
    public static Trip Create(
        string riderId,
        string scooterId,
        Location startLocation,
        double initialBatteryLevel,
        Guid? id = null,
        DateTimeOffset? createdAt = null)
    {
        return new Trip(
            id ?? Guid.NewGuid(),
            riderId,
            scooterId,
            startLocation,
            initialBatteryLevel,
            createdAt ?? DateTimeOffset.UtcNow);
    }

    public static Trip CreateAndStart(
        string riderId,
        string scooterId,
        Location startLocation,
        double initialBatteryLevel,
        Guid? id = null,
        DateTimeOffset? startedAt = null)
    {
        DateTimeOffset timestamp = startedAt ?? DateTimeOffset.UtcNow;
        Trip trip = Create(riderId, scooterId, startLocation, initialBatteryLevel, id, timestamp);
        trip.Start(timestamp);
        return trip;
    }
}
