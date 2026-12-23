using EcoRide.Domain.Exceptions;
using EcoRide.Domain.ValueObjects;

namespace EcoRide.Domain.Tests;

public sealed class LocationTests
{
    [Fact]
    public void Create_WithValidCoordinates_ReturnsLocation()
    {
        Location location = Location.Create(40.416775, -3.703790);

        Assert.Equal(40.416775, location.Latitude);
        Assert.Equal(-3.703790, location.Longitude);
    }

    [Theory]
    [InlineData(-90.1, 0)]
    [InlineData(90.1, 0)]
    [InlineData(0, -180.1)]
    [InlineData(0, 180.1)]
    public void Create_WithOutOfRangeCoordinates_ThrowsDomainException(double lat, double lon)
    {
        Assert.Throws<DomainException>(() => Location.Create(lat, lon));
    }

    [Fact]
    public void Equality_SameCoordinates_AreEqualByValue()
    {
        Location loc1 = Location.Create(40.416775, -3.703790);
        Location loc2 = Location.Create(40.416775, -3.703790);

        Assert.Equal(loc1, loc2);
    }

    [Fact]
    public void DistanceToKm_BetweenTwoPoints_ReturnsPositiveDistance()
    {
        Location start = Location.Create(40.416775, -3.703790);
        Location end = Location.Create(40.425000, -3.695000);

        double distance = start.DistanceToKm(end);

        Assert.True(distance > 1.0 && distance < 1.5);
    }
}
