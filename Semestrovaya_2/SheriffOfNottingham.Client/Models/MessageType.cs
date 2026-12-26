using System.Text.Json.Serialization;

namespace SheriffOfNottingham.Models;

[JsonConverter(typeof(JsonStringEnumConverter<MessageType>))]
public enum MessageType
{
    Join,
    Market,
    Bag,
    Inspect,
    SkipInspect,
    Players,
    Start,
    Role,
    Hand,
    Discard,
    BagResult,
    Bags,
    InspectResult,
    GameState,
    Error,
    GameResult
}