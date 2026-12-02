using Npgsql;

namespace CustomHttpServer.ORM;

public class OrmContext : IOrmContext
{
    private readonly string _connectionString;
    private readonly SqlQueryBuilder _queryBuilder;
    private readonly EntityMapper _entityMapper;

    public OrmContext(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException(
                "Connection string cannot be empty.",
                nameof(connectionString));

        _connectionString = connectionString;
        _queryBuilder = new SqlQueryBuilder();
        _entityMapper = new EntityMapper();
    }

    public async Task<List<T>> GetAllAsync<T>(
        string tableName,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var query = _queryBuilder.BuildSelectAll(tableName);

        var result = new List<T>();

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            CreateCommand(connection, query);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(_entityMapper.Map<T>(reader));
        }

        return result;
    }

    public async Task<T?> GetByIdAsync<T>(
        string tableName,
        int id,
        CancellationToken cancellationToken = default,
        string idColumn = "Id")
        where T : class, new()
    {
        var query = _queryBuilder.BuildSelectById(
            tableName, id, idColumn);

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            CreateCommand(connection, query);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return _entityMapper.Map<T>(reader);
    }

    public async Task<int> InsertAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        var query = _queryBuilder.BuildInsert(tableName, entity);

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            CreateCommand(connection, query);

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> UpdateAsync<T>(
        string tableName,
        int id,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        var query = _queryBuilder.BuildUpdate(tableName, id, entity);

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            CreateCommand(connection, query);

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> DeleteAsync(
        string tableName,
        int id,
        CancellationToken cancellationToken = default,
        string idColumn = "Id")
    {
        var query = _queryBuilder.BuildDelete(
            tableName, id, idColumn);

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            CreateCommand(connection, query);

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static NpgsqlCommand CreateCommand(
        NpgsqlConnection connection,
        SqlQuery query)
    {
        var command = connection.CreateCommand();

        command.CommandText = query.CommandText;

        foreach (var parameter in query.Parameters)
        {
            command.Parameters.AddWithValue(
                parameter.Key,
                parameter.Value ?? DBNull.Value);
        }

        return command;
    }
}