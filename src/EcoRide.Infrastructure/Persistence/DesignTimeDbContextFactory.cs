using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EcoRide.Infrastructure.Persistence;

/// <summary>
/// Enables running `dotnet ef migrations add` directly against EcoRide.Infrastructure.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EcoRideDbContext>
{
    public EcoRideDbContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<EcoRideDbContext> optionsBuilder = new();
        optionsBuilder.UseSqlServer(
            "Server=localhost,1435;Database=ecoridedb;User Id=sa;Password=EcoRide_Dev!2026;TrustServerCertificate=True;");

        return new EcoRideDbContext(optionsBuilder.Options);
    }
}
