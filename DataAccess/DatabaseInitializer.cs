using Npgsql;
namespace Semestrovka_1.DataAccess;

public static class DatabaseInitializer
{
    public static void Initialize(Settings settings, string root)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = settings.Database.Host, Port = int.Parse(settings.Database.Port),
            Database = "postgres", Username = settings.Database.Username, Password = settings.Database.Password,
            Timeout = 5, CommandTimeout = 15, GssEncryptionMode = GssEncryptionMode.Disable
        };
        using (var connection = new NpgsqlConnection(builder.ConnectionString))
        {
            connection.Open();
            using var check = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
            check.Parameters.AddWithValue("name", settings.Database.Name);
            if (check.ExecuteScalar() == null)
            {
                string name = new NpgsqlCommandBuilder().QuoteIdentifier(settings.Database.Name);
                using var create = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
                create.ExecuteNonQuery();
                Console.WriteLine("Создана база данных: " + settings.Database.Name);
            }
        }
        using var database = new DatabaseConnection(settings).CreateConnection();
        database.Open();
        using var transaction = database.BeginTransaction();
        foreach (string file in new[] { "01-schema.sql", "02-seed.sql" })
        {
            using var command = new NpgsqlCommand(File.ReadAllText(Path.Combine(root, "Sql", file)), database, transaction);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
        Console.WriteLine("PostgreSQL подключён, таблицы и начальные данные готовы.");
    }
}
