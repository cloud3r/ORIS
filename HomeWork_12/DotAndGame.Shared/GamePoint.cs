namespace DotAndGame.Shared;

/// <summary>
/// Точка на игровом поле.
/// X и Y хранятся в относительных координатах от 0 до 1.
/// </summary>
public class GamePoint
{
    public float X { get; set; }

    public float Y { get; set; }

    /// <summary>
    /// Идентификатор игрока, который поставил точку.
    /// </summary>
    public string PlayerId { get; set; } = string.Empty;

    /// <summary>
    /// Цвет точки в формате #RRGGBB. Назначается сервером в момент создания
    /// точки и больше не меняется (даже если игрок отключился).
    /// </summary>
    public string Color { get; set; } = string.Empty;
}
