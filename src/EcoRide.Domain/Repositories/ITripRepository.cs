using EcoRide.Domain.Entities;

namespace EcoRide.Domain.Repositories;

public interface ITripRepository
{
    Task AddAsync(Trip trip, CancellationToken cancellationToken = default);
    Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpdateAsync(Trip trip, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
