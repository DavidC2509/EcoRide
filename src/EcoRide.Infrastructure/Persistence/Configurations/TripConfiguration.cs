using EcoRide.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoRide.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent API configuration for the <see cref="Trip"/> Aggregate Root,
/// mapping <see cref="Domain.ValueObjects.Location"/> Value Objects as Owned Types.
/// </summary>
public sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable("Trips");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.RiderId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.ScooterId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(t => t.InitialBatteryLevel)
            .IsRequired();

        builder.Property(t => t.FinalBatteryLevel);

        builder.Property(t => t.DistanceKm)
            .IsRequired();

        builder.Property(t => t.TotalCost)
            .HasPrecision(10, 2);

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.StartedAt);
        builder.Property(t => t.EndedAt);

        // Owned Value Object: StartLocation
        builder.OwnsOne(t => t.StartLocation, loc =>
        {
            loc.Property(l => l.Latitude)
                .HasColumnName("StartLatitude")
                .IsRequired();

            loc.Property(l => l.Longitude)
                .HasColumnName("StartLongitude")
                .IsRequired();
        });

        // Owned Value Object: EndLocation (optional until trip completes)
        builder.OwnsOne(t => t.EndLocation, loc =>
        {
            loc.Property(l => l.Latitude)
                .HasColumnName("EndLatitude");

            loc.Property(l => l.Longitude)
                .HasColumnName("EndLongitude");
        });

        builder.HasIndex(t => t.RiderId);
        builder.HasIndex(t => t.ScooterId);
        builder.HasIndex(t => t.CreatedAt);
    }
}
