namespace DotAndGame.Shared;

/// <summary>
/// Игрок, подключённый к игре.
/// </summary>
public class Player
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Цвет игрока в формате #RRGGBB. Назначается сервером.
    /// </summary>
    public string Color { get; set; } = string.Empty;
}
