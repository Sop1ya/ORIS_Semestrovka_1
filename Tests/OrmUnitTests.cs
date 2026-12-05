using System.Data;
using NpgsqlTypes;
using Semestrovka_1.Framework.ORM;
using Semestrovka_1.Models;
using Xunit;

namespace Semestrovka_1.Tests;

public class OrmUnitTests
{
    [Fact]
    public void InsertKeepsUserTextInParametersAndDoesNotInsertPrimaryKey()
    {
        const string text = "'; DROP TABLE cards; --";
        using var command = MiniOrm<Card>.InsertCommand(new Card { Id = 42, Name = text, Color = "Красный", Value = 5, IsAction = true });
        Assert.StartsWith("INSERT INTO \"cards\"", command.CommandText);
        Assert.EndsWith("RETURNING id", command.CommandText);
        Assert.DoesNotContain(text, command.CommandText);
        Assert.DoesNotContain("\"id\"", command.CommandText);
        Assert.False(command.Parameters.Contains("Id"));
        Assert.Equal(text, command.Parameters["Name"].Value);
        Assert.Equal(5, command.Parameters["Value"].Value);
        Assert.Equal(NpgsqlDbType.Integer, command.Parameters["Value"].NpgsqlDbType);
        Assert.Equal(NpgsqlDbType.Boolean, command.Parameters["IsAction"].NpgsqlDbType);
        Assert.Contains("\"is_action\"", command.CommandText);
        Assert.Contains("\"image_path\"", command.CommandText);
    }

    [Fact]
    public void UpdateUsesPrimaryKeyOnlyInWhereClause()
    {
        using var command = MiniOrm<User>.UpdateCommand(new User { Id = 7, Login = "user", Role = "User" });
        Assert.StartsWith("UPDATE \"users\" SET", command.CommandText);
        Assert.EndsWith("WHERE id = @id", command.CommandText);
        Assert.DoesNotContain("\"id\" =", command.CommandText);
        Assert.Equal(7, command.Parameters["id"].Value);
        Assert.Equal("user", command.Parameters["Login"].Value);
        Assert.Equal(NpgsqlDbType.TimestampTz, command.Parameters["CreatedAt"].NpgsqlDbType);
    }

    [Fact]
    public void DeleteTargetsOneIdThroughParameter()
    {
        using var command = MiniOrm<Card>.DeleteCommand(123);
        Assert.Equal("DELETE FROM \"cards\" WHERE id = @id", command.CommandText);
        Assert.Single(command.Parameters);
        Assert.Equal(123, command.Parameters["id"].Value);
    }

    [Fact]
    public void FindUsesMappedColumnAndParameter()
    {
        const string login = "' OR 1=1 --";
        using var command = MiniOrm<User>.SelectCommand(nameof(User.Login), login);
        Assert.Contains("FROM \"users\" WHERE \"login\" = @value LIMIT 1", command.CommandText);
        Assert.DoesNotContain(login, command.CommandText);
        Assert.Equal(login, command.Parameters["value"].Value);
    }

    [Theory]
    [InlineData("login; DROP TABLE users")]
    [InlineData("UnknownProperty")]
    public void FindRejectsFieldsNotPresentInModel(string field)
        => Assert.Throws<ArgumentException>(() => MiniOrm<User>.SelectCommand(field, "value"));

    [Fact]
    public void NullableForeignKeyHasSqlTypeEvenWhenNull()
    {
        using var command = MiniOrm<NullableRow>.InsertCommand(new NullableRow());
        Assert.Equal(DBNull.Value, command.Parameters["UserId"].Value);
        Assert.Equal(NpgsqlDbType.Integer, command.Parameters["UserId"].NpgsqlDbType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(7)]
    public void RowMappingUsesColumnNamesAndReadsNullableForeignKey(int? userId)
    {
        var table = new DataTable();
        table.Columns.Add("message", typeof(string));
        table.Columns.Add("user_id", typeof(int));
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("created_at", typeof(DateTime));
        table.Columns.Add("email", typeof(string));
        table.Columns.Add("name", typeof(string));
        var date = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        table.Rows.Add("Message <>&", (object?)userId ?? DBNull.Value, 5, date, "name@example.com", "Имя");
        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());
        var result = MiniOrm<NullableRow>.Map(reader);
        Assert.Equal(5, result.Id);
        Assert.Equal("Имя", result.Name);
        Assert.Equal("Message <>&", result.Message);
        Assert.Equal("name@example.com", result.Email);
        Assert.Equal(date, result.CreatedAt);
        Assert.Equal(userId, result.UserId);
    }
}

[Table("nullable_rows")]
public class NullableRow : Entity
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? UserId { get; set; }
}