using EcoRide.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoRide.Infrastructure.Persistence;

public sealed class EcoRideDbContext : DbContext
{
    public EcoRideDbContext(DbContextOptions<EcoRideDbContext> options) : base(options)
    {
    }

    public DbSet<Trip> Trips => Set<Trip>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EcoRideDbContext).Assembly);
    }
}
