using System.Data;
using EcoRide.Application.Abstractions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace EcoRide.Infrastructure.Persistence;

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("ecoridedb")
            ?? throw new InvalidOperationException("Connection string 'ecoridedb' was not configured.");
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}
