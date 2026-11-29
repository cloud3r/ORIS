using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using System.Globalization;
using System.Reflection;

namespace CustomHttpServer.ORM;

public class EntityMapper
{
    public T Map<T>(DbDataReader reader)
        where T : class, new()
    {
        var entity = new T();

        var properties = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
            .ToList();

        var columns = new Dictionary<string, int>(
            StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < reader.FieldCount; i++)
        {
            columns[reader.GetName(i)] = i;
        }

        foreach (var property in properties)
        {
            var attribute = property.GetCustomAttribute<ColumnAttribute>();

            string columnName = attribute?.Name ?? property.Name;

            if (!columns.TryGetValue(columnName, out int ordinal))
                continue;

            if (reader.IsDBNull(ordinal))
            {
                if (!property.PropertyType.IsValueType ||
                    Nullable.GetUnderlyingType(property.PropertyType) != null)
                {
                    property.SetValue(entity, null);
                }

                continue;
            }

            object value = reader.GetValue(ordinal);

            object? convertedValue = ConvertValue(
                value,
                property.PropertyType);

            property.SetValue(entity, convertedValue);
        }

        return entity;
    }

    private static object? ConvertValue(object value, Type targetType)
    {
        Type actualType =
            Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (actualType.IsAssignableFrom(value.GetType()))
            return value;

        if (actualType.IsEnum)
        {
            return value is string text
                ? Enum.Parse(actualType, text, true)
                : Enum.ToObject(actualType, value);
        }

        if (actualType == typeof(Guid))
            return Guid.Parse(value.ToString()!);

        if (actualType == typeof(DateTimeOffset))
        {
            return value is DateTime dateTime
                ? new DateTimeOffset(dateTime)
                : DateTimeOffset.Parse(
                    value.ToString()!,
                    CultureInfo.InvariantCulture);
        }

        return Convert.ChangeType(
            value,
            actualType,
            CultureInfo.InvariantCulture);
    }
}