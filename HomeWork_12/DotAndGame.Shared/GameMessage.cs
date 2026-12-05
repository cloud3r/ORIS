using System.Text.Json;

namespace DotAndGame.Shared;

/// <summary>
/// Сетевое сообщение. Одна модель используется для всех типов сообщений
/// (см. <see cref="MessageTypes"/>). Сообщение передаётся одной строкой JSON,
/// заканчивающейся символом перевода строки.
/// </summary>
public class GameMessage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string Type { get; set; } = string.Empty;

    /// <summary>Имя игрока (Join).</summary>
    public string? Name { get; set; }

    /// <summary>
    /// Идентификатор игрока: автор точки (PointAdded)
    /// или идентификатор самого получателя (GameState).
    /// </summary>
    public string? PlayerId { get; set; }

    public float X { get; set; }

    public float Y { get; set; }

    /// <summary>Цвет точки (PointAdded).</summary>
    public string? Color { get; set; }

    public List<Player>? Players { get; set; }

    public List<GamePoint>? Points { get; set; }

    /// <summary>Текст ошибки (Error).</summary>
    public string? Error { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>
    /// Разбирает строку JSON. Возвращает null, если строка не является
    /// корректным сообщением.
    /// </summary>
    public static GameMessage? FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<GameMessage>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
