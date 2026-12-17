using Npgsql;

namespace Molokozavod.Services;

public sealed class DatabaseService
{
    private readonly string _connectionString;
    public DatabaseService(string connectionString) => _connectionString = connectionString;
    public async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }
}
