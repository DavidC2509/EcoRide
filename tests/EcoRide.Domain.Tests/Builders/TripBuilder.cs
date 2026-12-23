using EcoRide.Domain.Entities;
using EcoRide.Domain.Factories;
using EcoRide.Domain.ValueObjects;

namespace EcoRide.Domain.Tests.Builders;

/// <summary>
/// Test Data Builder (TDD) for constructing deterministic <see cref="Trip"/> instances via <see cref="TripFactory"/>.
/// </summary>
public sealed class TripBuilder
{
    private Guid? _id;
    private string _riderId = "rider-001";
    private string _scooterId = "scooter-abc-123";
    private Location _startLocation = Location.Create(40.416775, -3.703790);
    private double _initialBatteryLevel = 85.0;
    private DateTimeOffset _createdAt = new(2026, 5, 24, 10, 0, 0, TimeSpan.Zero);
    private bool _shouldStart;
    private DateTimeOffset? _startedAt;

    public TripBuilder WithId(Guid id)
    {
        _id = id;
        return this;
    }

    public TripBuilder WithRiderId(string riderId)
    {
        _riderId = riderId;
        return this;
    }

    public TripBuilder WithScooterId(string scooterId)
    {
        _scooterId = scooterId;
        return this;
    }

    public TripBuilder WithStartLocation(double latitude, double longitude)
    {
        _startLocation = Location.Create(latitude, longitude);
        return this;
    }

    public TripBuilder WithInitialBattery(double batteryLevel)
    {
        _initialBatteryLevel = batteryLevel;
        return this;
    }

    public TripBuilder CreatedAt(DateTimeOffset timestamp)
    {
        _createdAt = timestamp;
        return this;
    }

    public TripBuilder Started(DateTimeOffset? startedAt = null)
    {
        _shouldStart = true;
        _startedAt = startedAt ?? _createdAt;
        return this;
    }

    public Trip Build()
    {
        Trip trip = TripFactory.Create(
            _riderId,
            _scooterId,
            _startLocation,
            _initialBatteryLevel,
            _id,
            _createdAt);

        if (_shouldStart)
        {
            trip.Start(_startedAt);
        }

        return trip;
    }
}
