using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace CustomHttpServer.ORM;

public class SqlQueryBuilder
{
    public SqlQuery BuildInsert<T>(string tableName, T entity)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        string table = SqlIdentifierValidator.Validate(tableName);

        PropertyInfo? keyProperty = GetKeyProperty(typeof(T));

        var properties = GetProperties(typeof(T))
            .Where(p => p != keyProperty)
            .ToList();

        if (properties.Count == 0)
            throw new InvalidOperationException(
                "Entity has no insertable properties.");

        var columns = properties
            .Select(GetColumnName)
            .Select(SqlIdentifierValidator.Validate)
            .ToList();

        var parameters = new Dictionary<string, object?>();
        var parameterNames = new List<string>();

        for (int i = 0; i < properties.Count; i++)
        {
            string parameterName = $"p{i}";

            parameterNames.Add($"@{parameterName}");
            parameters.Add(
                parameterName,
                properties[i].GetValue(entity));
        }

        string sql =
            $"INSERT INTO {table} ({string.Join(", ", columns)}) " +
            $"VALUES ({string.Join(", ", parameterNames)})";

        return new SqlQuery(sql, parameters);
    }

    public SqlQuery BuildUpdate<T>(
        string tableName,
        int id,
        T entity)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        string table = SqlIdentifierValidator.Validate(tableName);

        PropertyInfo keyProperty = GetKeyProperty(typeof(T))
            ?? throw new InvalidOperationException(
                "Entity must have a key property.");

        string keyColumn = SqlIdentifierValidator.Validate(
            GetColumnName(keyProperty));

        var properties = GetProperties(typeof(T))
            .Where(p => p != keyProperty)
            .ToList();

        if (properties.Count == 0)
            throw new InvalidOperationException(
                "Entity has no updatable properties.");

        var parameters = new Dictionary<string, object?>();
        var assignments = new List<string>();

        for (int i = 0; i < properties.Count; i++)
        {
            string column = SqlIdentifierValidator.Validate(
                GetColumnName(properties[i]));

            string parameterName = $"p{i}";

            assignments.Add($"{column} = @{parameterName}");

            parameters.Add(
                parameterName,
                properties[i].GetValue(entity));
        }

        parameters.Add("id", id);

        string sql =
            $"UPDATE {table} SET {string.Join(", ", assignments)} " +
            $"WHERE {keyColumn} = @id";

        return new SqlQuery(sql, parameters);
    }

    public SqlQuery BuildDelete(
        string tableName,
        int id,
        string idColumn = "Id")
    {
        string table = SqlIdentifierValidator.Validate(tableName);
        string column = SqlIdentifierValidator.Validate(idColumn);

        string sql =
            $"DELETE FROM {table} WHERE {column} = @id";

        return new SqlQuery(
            sql,
            new Dictionary<string, object?>
            {
                ["id"] = id
            });
    }

    public SqlQuery BuildSelectAll(string tableName)
    {
        string table = SqlIdentifierValidator.Validate(tableName);

        return new SqlQuery(
            $"SELECT * FROM {table}",
            new Dictionary<string, object?>());
    }

    public SqlQuery BuildSelectById(
        string tableName,
        int id,
        string idColumn = "Id")
    {
        string table = SqlIdentifierValidator.Validate(tableName);
        string column = SqlIdentifierValidator.Validate(idColumn);

        return new SqlQuery(
            $"SELECT * FROM {table} WHERE {column} = @id",
            new Dictionary<string, object?>
            {
                ["id"] = id
            });
    }

    private static List<PropertyInfo> GetProperties(Type type)
    {
        return type.GetProperties(
                BindingFlags.Public | BindingFlags.Instance)
            .Where(p =>
                p.CanRead &&
                p.CanWrite &&
                p.GetIndexParameters().Length == 0 &&
                p.GetCustomAttribute<NotMappedAttribute>() == null &&
                IsScalarType(p.PropertyType))
            .ToList();
    }

    private static bool IsScalarType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return type.IsPrimitive ||
               type.IsEnum ||
               type == typeof(string) ||
               type == typeof(decimal) ||
               type == typeof(DateTime) ||
               type == typeof(DateTimeOffset) ||
               type == typeof(DateOnly) ||
               type == typeof(TimeOnly) ||
               type == typeof(TimeSpan) ||
               type == typeof(Guid) ||
               type == typeof(byte[]);
    }

    private static PropertyInfo? GetKeyProperty(Type type)
    {
        var properties = type.GetProperties(
            BindingFlags.Public | BindingFlags.Instance);

        var attributedKeys = properties
            .Where(p => p.GetCustomAttribute<KeyAttribute>() != null)
            .ToList();

        if (attributedKeys.Count > 1)
            throw new InvalidOperationException(
                "Entity cannot have multiple key properties.");

        if (attributedKeys.Count == 1)
            return attributedKeys[0];

        return properties.FirstOrDefault(p =>
            string.Equals(
                GetColumnName(p),
                "Id",
                StringComparison.OrdinalIgnoreCase));
    }

    private static string GetColumnName(PropertyInfo property)
    {
        var columnAttribute =
            property.GetCustomAttribute<ColumnAttribute>();

        return columnAttribute?.Name ?? property.Name;
    }
}

public record SqlQuery(
    string CommandText,
    IReadOnlyDictionary<string, object?> Parameters);