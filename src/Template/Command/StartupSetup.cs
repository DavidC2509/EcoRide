using Core.Cqrs.Domain.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Template.Command.Database;

namespace Template.Command;

public static class StartupSetup
{
    /// <summary>Registra el DbContext (SQL Server) y los repositorios genéricos.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<DataBaseContext>(options =>
            options.UseSqlServer(
                connectionString,
                x => x.MigrationsAssembly(typeof(DataBaseContext).Assembly.GetName().Name).EnableRetryOnFailure()));

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped(typeof(IReadRepository<>), typeof(EfRepository<>));
        return services;
    }
}
