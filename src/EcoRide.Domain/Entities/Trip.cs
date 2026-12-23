using EcoRide.Domain.Enums;
using EcoRide.Domain.Exceptions;
using EcoRide.Domain.ValueObjects;

namespace EcoRide.Domain.Entities;

/// <summary>
/// Aggregate Root representing a scooter trip in EcoRide.
/// Constructor is internal to enforce creation via TripFactory.
/// </summary>
public sealed class Trip
{
    public const double CriticalBatteryThreshold = 15.0;
    public const decimal BaseUnlockFee = 1.00m;
    public const decimal RatePerMinute = 0.25m;
    public const decimal RatePerKm = 0.50m;

    public Guid Id { get; private set; }
    public string RiderId { get; private set; } = string.Empty;
    public string ScooterId { get; private set; } = string.Empty;
    public Location StartLocation { get; private set; } = null!;
    public Location? EndLocation { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public TripStatus Status { get; private set; }
    public double InitialBatteryLevel { get; private set; }
    public double? FinalBatteryLevel { get; private set; }
    public double DistanceKm { get; private set; }
    public decimal? TotalCost { get; private set; }

    // Parameterless constructor required by EF Core
    private Trip()
    {
    }

    /// <summary>
    /// Internal constructor enforcing creation through <see cref="Factories.TripFactory"/>.
    /// </summary>
    internal Trip(
        Guid id,
        string riderId,
        string scooterId,
        Location startLocation,
        double initialBatteryLevel,
        DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Trip Id cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(riderId))
        {
            throw new DomainException("RiderId is required.");
        }

        if (string.IsNullOrWhiteSpace(scooterId))
        {
            throw new DomainException("ScooterId is required.");
        }

        ArgumentNullException.ThrowIfNull(startLocation);

        ValidateBatteryLevel(initialBatteryLevel, nameof(initialBatteryLevel));

        if (initialBatteryLevel < CriticalBatteryThreshold)
        {
            throw new DomainException(
                $"Cannot initialize trip: scooter '{scooterId}' battery ({initialBatteryLevel}%) is below minimum operating threshold ({CriticalBatteryThreshold}%).");
        }

        Id = id;
        RiderId = riderId.Trim();
        ScooterId = scooterId.Trim();
        StartLocation = startLocation;
        InitialBatteryLevel = initialBatteryLevel;
        CreatedAt = createdAt;
        Status = TripStatus.Created;
    }

    public void Start(DateTimeOffset? startedAt = null)
    {
        if (Status != TripStatus.Created)
        {
            throw new DomainException($"Trip '{Id}' cannot be started from status '{Status}'.");
        }

        StartedAt = startedAt ?? DateTimeOffset.UtcNow;
        Status = TripStatus.Active;
    }

    public void Complete(Location endLocation, double finalBatteryLevel, DateTimeOffset? endedAt = null)
    {
        if (Status != TripStatus.Active)
        {
            throw new DomainException($"Trip '{Id}' cannot be completed because its status is '{Status}'.");
        }

        ArgumentNullException.ThrowIfNull(endLocation);
        ValidateBatteryLevel(finalBatteryLevel, nameof(finalBatteryLevel));

        DateTimeOffset completionTime = endedAt ?? DateTimeOffset.UtcNow;
        if (StartedAt.HasValue && completionTime < StartedAt.Value)
        {
            throw new DomainException("Trip end time cannot be earlier than start time.");
        }

        EndLocation = endLocation;
        FinalBatteryLevel = finalBatteryLevel;
        EndedAt = completionTime;
        DistanceKm = StartLocation.DistanceToKm(endLocation);

        double durationMinutes = StartedAt.HasValue
            ? Math.Max(1.0, (completionTime - StartedAt.Value).TotalMinutes)
            : 1.0;

        TotalCost = Math.Round(
            BaseUnlockFee + ((decimal)durationMinutes * RatePerMinute) + ((decimal)DistanceKm * RatePerKm),
            2);

        Status = TripStatus.Completed;
    }

    public void Cancel()
    {
        if (Status is TripStatus.Completed or TripStatus.Cancelled)
        {
            throw new DomainException($"Trip '{Id}' cannot be cancelled from status '{Status}'.");
        }

        Status = TripStatus.Cancelled;
        EndedAt = DateTimeOffset.UtcNow;
    }

    public bool HasCriticalBatteryAlert() =>
        FinalBatteryLevel.HasValue && FinalBatteryLevel.Value < CriticalBatteryThreshold;

    private static void ValidateBatteryLevel(double level, string parameterName)
    {
        if (level is < 0.0 or > 100.0)
        {
            throw new DomainException($"{parameterName} must be between 0 and 100. Received: {level}.");
        }
    }
}
