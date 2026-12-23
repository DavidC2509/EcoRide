using System.Reflection;
using EcoRide.Domain.Entities;
using EcoRide.Domain.Enums;
using EcoRide.Domain.Exceptions;
using EcoRide.Domain.Tests.Builders;
using EcoRide.Domain.ValueObjects;

namespace EcoRide.Domain.Tests;

public sealed class TripTests
{
    [Fact]
    public void Trip_HasNoPublicConstructors_EnforcingTripFactoryUsage()
    {
        ConstructorInfo[] publicConstructors = typeof(Trip).GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        Assert.Empty(publicConstructors);
    }

    [Fact]
    public void Build_ViaTripBuilder_CreatesTripInCreatedStatus()
    {
        Trip trip = new TripBuilder()
            .WithRiderId("rider-42")
            .WithScooterId("scooter-abc-123")
            .WithInitialBattery(90.0)
            .Build();

        Assert.NotEqual(Guid.Empty, trip.Id);
        Assert.Equal("rider-42", trip.RiderId);
        Assert.Equal("scooter-abc-123", trip.ScooterId);
        Assert.Equal(TripStatus.Created, trip.Status);
        Assert.Null(trip.StartedAt);
    }

    [Fact]
    public void Start_FromCreatedStatus_TransitionsToActive()
    {
        DateTimeOffset startTime = new(2026, 5, 24, 10, 5, 0, TimeSpan.Zero);
        Trip trip = new TripBuilder().Build();

        trip.Start(startTime);

        Assert.Equal(TripStatus.Active, trip.Status);
        Assert.Equal(startTime, trip.StartedAt);
    }

    [Fact]
    public void Start_WhenAlreadyActive_ThrowsDomainException()
    {
        Trip trip = new TripBuilder().Started().Build();

        Assert.Throws<DomainException>(() => trip.Start());
    }

    [Fact]
    public void Create_WithBatteryBelowCriticalThreshold_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TripBuilder().WithInitialBattery(10.0).Build());
    }

    [Fact]
    public void Complete_ActiveTripWithCriticalBattery_CalculatesCostAndFlagsAlert()
    {
        DateTimeOffset startTime = new(2026, 5, 24, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset endTime = new(2026, 5, 24, 10, 15, 0, TimeSpan.Zero);

        Trip trip = new TripBuilder()
            .WithStartLocation(40.416775, -3.703790)
            .WithInitialBattery(28.0)
            .CreatedAt(startTime)
            .Started(startTime)
            .Build();

        Location endLocation = Location.Create(40.425000, -3.695000);
        trip.Complete(endLocation, finalBatteryLevel: 9.0, endedAt: endTime);

        Assert.Equal(TripStatus.Completed, trip.Status);
        Assert.Equal(endLocation, trip.EndLocation);
        Assert.Equal(9.0, trip.FinalBatteryLevel);
        Assert.True(trip.HasCriticalBatteryAlert());
        Assert.True(trip.DistanceKm > 0);
        Assert.NotNull(trip.TotalCost);
        Assert.True(trip.TotalCost > Trip.BaseUnlockFee);
    }

    [Fact]
    public void Complete_WhenNotActive_ThrowsDomainException()
    {
        Trip trip = new TripBuilder().Build();

        Assert.Throws<DomainException>(() =>
            trip.Complete(Location.Create(40.42, -3.70), 50.0));
    }

    [Fact]
    public void Complete_WithEndTimeEarlierThanStartTime_ThrowsDomainException()
    {
        DateTimeOffset startTime = new(2026, 5, 24, 10, 15, 0, TimeSpan.Zero);
        DateTimeOffset earlierEndTime = new(2026, 5, 24, 10, 0, 0, TimeSpan.Zero);

        Trip trip = new TripBuilder().CreatedAt(startTime).Started(startTime).Build();

        Assert.Throws<DomainException>(() =>
            trip.Complete(Location.Create(40.42, -3.70), 50.0, earlierEndTime));
    }

    [Fact]
    public void Cancel_ActiveTrip_TransitionsToCancelled()
    {
        Trip trip = new TripBuilder().Started().Build();

        trip.Cancel();

        Assert.Equal(TripStatus.Cancelled, trip.Status);
        Assert.NotNull(trip.EndedAt);
    }
}
