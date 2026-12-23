using EcoRide.Domain.Entities;
using EcoRide.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EcoRide.Infrastructure.Persistence;

public sealed class TripRepository : ITripRepository
{
    private readonly EcoRideDbContext _dbContext;

    public TripRepository(EcoRideDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        await _dbContext.Trips.AddAsync(trip, cancellationToken);
    }

    public async Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Trips.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public Task UpdateAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        _dbContext.Trips.Update(trip);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
