using System.Data;

namespace EcoRide.Application.Abstractions;

/// <summary>
/// Abstraction providing raw database connections for high-speed CQRS read queries (Dapper).
/// </summary>
public interface ISqlConnectionFactory
{
    IDbConnection CreateConnection();
}
