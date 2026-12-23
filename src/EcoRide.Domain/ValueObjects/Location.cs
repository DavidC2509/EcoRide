using EcoRide.Domain.Exceptions;

namespace EcoRide.Domain.ValueObjects;

/// <summary>
/// Immutable Value Object representing a geographic coordinate (WGS84).
/// </summary>
public sealed record Location
{
    private const double EarthRadiusKm = 6371.0;

    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    // Parameterless constructor for EF Core owned entity materialization
    private Location()
    {
    }

    private Location(double latitude, double longitude)
    {
        if (latitude is < -90.0 or > 90.0)
        {
            throw new DomainException($"Latitude must be between -90 and 90 degrees. Received: {latitude}.");
        }

        if (longitude is < -180.0 or > 180.0)
        {
            throw new DomainException($"Longitude must be between -180 and 180 degrees. Received: {longitude}.");
        }

        Latitude = Math.Round(latitude, 6);
        Longitude = Math.Round(longitude, 6);
    }

    public static Location Create(double latitude, double longitude) => new(latitude, longitude);

    /// <summary>
    /// Computes great-circle distance in kilometers using the Haversine formula.
    /// </summary>
    public double DistanceToKm(Location other)
    {
        ArgumentNullException.ThrowIfNull(other);

        double dLat = DegreesToRadians(other.Latitude - Latitude);
        double dLon = DegreesToRadians(other.Longitude - Longitude);

        double lat1 = DegreesToRadians(Latitude);
        double lat2 = DegreesToRadians(other.Latitude);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * Math.Cos(lat1) * Math.Cos(lat2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusKm * c, 4);
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);

    public override string ToString() => $"({Latitude:F6}, {Longitude:F6})";
}
