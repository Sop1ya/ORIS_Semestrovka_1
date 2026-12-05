using System.Reflection;
using System.Data;
using System.Text.RegularExpressions;
using Npgsql;
using Semestrovka_1.DataAccess;
using Semestrovka_1.Models;

namespace Semestrovka_1.Framework.ORM;

[AttributeUsage(AttributeTargets.Class)]
public class TableAttribute : Attribute
{
    public string Name { get; }

    public TableAttribute(string name)
    {
        Name = name;
    }
}

public class MiniOrm<T> where T : Entity, new()
{
    private readonly DatabaseConnection database;

    public MiniOrm(DatabaseConnection database)
    {
        this.database = database;
    }

    private static readonly PropertyInfo[] Properties = typeof(T).GetProperties().Where(p => p.CanRead && p.CanWrite).ToArray();
    private static readonly PropertyInfo[] Fields = Properties.Where(p => p.Name != nameof(Entity.Id)).ToArray();
    private static readonly string Table = Quote(typeof(T).GetCustomAttribute<TableAttribute>()?.Name
        ?? throw new InvalidOperationException("У модели отсутствует атрибут Table."));

    public static string Column(string property) => Regex.Replace(property, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();

    private static string Quote(string identifier)
    {
        if (!Regex.IsMatch(identifier, "^[a-z_][a-z0-9_]*$")) throw new ArgumentException("Недопустимое имя SQL.");
        return "\"" + identifier + "\"";
    }

    private static string Columns => string.Join(", ", Properties.Select(p => Quote(Column(p.Name))));

    public List<T> All() => Read(SelectCommand());
    public T? Find(int id) => FindBy(nameof(Entity.Id), id);

    public T? FindBy(string property, object value)
    {
        return Read(SelectCommand(property, value)).FirstOrDefault();
    }

    internal static NpgsqlCommand SelectCommand(string? property = null, object? value = null)
    {
        if (property == null) return new NpgsqlCommand($"SELECT {Columns} FROM {Table} ORDER BY id");
        var field = Properties.SingleOrDefault(p => p.Name == property) ?? throw new ArgumentException("Неизвестное поле.");
        ArgumentNullException.ThrowIfNull(value);
        var command = new NpgsqlCommand($"SELECT {Columns} FROM {Table} WHERE {Quote(Column(field.Name))} = @value LIMIT 1");
        command.Parameters.AddWithValue("value", value);
        return command;
    }

    private List<T> Read(NpgsqlCommand command)
    {
        using var ownedCommand = command;
        using var connection = database.CreateConnection();
        connection.Open();
        
        command.Connection = connection;
        using var reader = command.ExecuteReader();
        var result = new List<T>();
        while (reader.Read())
        {
            result.Add(Map(reader));
        }
        return result;
    }

    public int Insert(T item)
    {
        using var command = InsertCommand(item);
        using var connection = database.CreateConnection();
        connection.Open();
        command.Connection = connection;
        item.Id = Convert.ToInt32(command.ExecuteScalar());
        return item.Id;
    }

    public bool Update(T item)
    {
        using var command = UpdateCommand(item);
        using var connection = database.CreateConnection();
        connection.Open();
        command.Connection = connection;
        return command.ExecuteNonQuery() == 1;
    }

    public bool Delete(int id)
    {
        using var command = DeleteCommand(id);
        using var connection = database.CreateConnection();
        connection.Open();
        command.Connection = connection;
        return command.ExecuteNonQuery() == 1;
    }

    internal static NpgsqlCommand InsertCommand(T item)
    {
        string columns = string.Join(", ", Fields.Select(p => Quote(Column(p.Name))));
        string parameters = string.Join(", ", Fields.Select(p => "@" + p.Name));
        var command = new NpgsqlCommand($"INSERT INTO {Table} ({columns}) VALUES ({parameters}) RETURNING id");
        Bind(command, item);
        return command;
    }

    internal static NpgsqlCommand UpdateCommand(T item)
    {
        string assignments = string.Join(", ", Fields.Select(p => $"{Quote(Column(p.Name))} = @{p.Name}"));
        var command = new NpgsqlCommand($"UPDATE {Table} SET {assignments} WHERE id = @id");
        Bind(command, item);
        command.Parameters.AddWithValue("id", item.Id);
        return command;
    }

    internal static NpgsqlCommand DeleteCommand(int id)
    {
        var command = new NpgsqlCommand($"DELETE FROM {Table} WHERE id = @id");
        command.Parameters.AddWithValue("id", id);
        return command;
    }

    internal static T Map(IDataRecord row)
    {
        var item = new T();

        foreach (var property in Properties)
        {
            int index = row.GetOrdinal(Column(property.Name));
            object? value = row.IsDBNull(index) ? null : row.GetValue(index);

            property.SetValue(item, value);
        }

        return item;
    }

    private static void Bind(NpgsqlCommand command, T item)
    {
        foreach (var property in Fields)
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var parameter = new NpgsqlParameter { ParameterName = property.Name, Value = property.GetValue(item) ?? DBNull.Value };
            if (type == typeof(int))
                parameter.NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Integer;
            else if (type == typeof(bool))
                parameter.NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Boolean;
            else if (type == typeof(DateTime))
                parameter.NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.TimestampTz;
            else
                parameter.NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text;
            command.Parameters.Add(parameter);
        }
    }
}
