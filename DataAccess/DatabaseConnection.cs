using Npgsql;
using Semestrovka_1;

namespace Semestrovka_1.DataAccess;

public class DatabaseConnection
{
    private readonly string _connectionString;

    public DatabaseConnection(Settings settings)
    {
        var database = settings.Database;

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = database.Host,
            Port = int.Parse(database.Port),
            Database = database.Name,
            Username = database.Username,
            Password = database.Password,
            GssEncryptionMode = GssEncryptionMode.Disable
        };

        _connectionString = builder.ConnectionString;
    }

    public NpgsqlConnection CreateConnection()
    {
        return new NpgsqlConnection(_connectionString);
    }
}
