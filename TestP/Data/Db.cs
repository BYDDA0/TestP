using Microsoft.Data.SqlClient;

namespace TestP.Data;

/// <summary>Тонкий слой доступа к SQL Server без ORM.</summary>
public static class Db
{
    private static readonly Lazy<string> ConnectionString =
        new(() => DatabaseSettings.Load().ConnectionString);

    public static SqlConnection CreateConnection() => new(ConnectionString.Value);

    public static async Task<List<T>> QueryAsync<T>(
        string sql,
        Func<SqlDataReader, T> map,
        params SqlParameter[] parameters)
    {
        var result = new List<T>();

        await using var connection = CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result.Add(map(reader));

        return result;
    }

    public static async Task<object?> ScalarAsync(string sql, params SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        return await command.ExecuteScalarAsync();
    }

    public static async Task<int> ExecuteAsync(string sql, params SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        return await command.ExecuteNonQueryAsync();
    }

    public static async Task<bool> TestConnectionAsync()
    {
        try
        {
            await using var connection = CreateConnection();
            await connection.OpenAsync();
            return connection.State == System.Data.ConnectionState.Open;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    public static SqlParameter Param(string name, object? value) =>
        new(name, value ?? DBNull.Value);

    // --- Удобные методы чтения колонок (NULL-safe) -------------------------

    public static string Str(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? string.Empty : reader.GetString(index);
    }

    public static string? StrNullable(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? null : reader.GetString(index);
    }

    public static int Int(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index));
    }

    public static int? IntNullable(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? null : Convert.ToInt32(reader.GetValue(index));
    }

    public static bool Bool(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return !reader.IsDBNull(index) && Convert.ToBoolean(reader.GetValue(index));
    }

    public static long Long(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? 0 : Convert.ToInt64(reader.GetValue(index));
    }

    public static DateTime Date(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? DateTime.MinValue : Convert.ToDateTime(reader.GetValue(index));
    }

    public static DateTime? DateNullable(this SqlDataReader reader, string name)
    {
        var index = reader.GetOrdinal(name);
        return reader.IsDBNull(index) ? null : Convert.ToDateTime(reader.GetValue(index));
    }
}
