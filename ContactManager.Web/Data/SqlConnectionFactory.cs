using System.Data;
using Microsoft.Data.SqlClient;

namespace ContactManager.Web.Data;

/// <summary>
/// Creates a new, unopened SqlConnection per call. Dapper opens/closes the
/// connection for each operation, so we never hold a connection open longer
/// than a single unit of work.
/// </summary>
public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in configuration.");
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}
