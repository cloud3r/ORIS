namespace DotAndGame.Shared;

/// <summary>
/// Значения поля GameMessage.Type.
/// </summary>
public static class MessageTypes
{
    // Клиент -> сервер
    public const string Join = "Join";
    public const string PlacePoint = "PlacePoint";

    // Сервер -> клиент
    public const string GameState = "GameState";
    public const string Players = "Players";
    public const string PointAdded = "PointAdded";
    public const string Error = "Error";
}
