using System.Text.Json.Serialization;

namespace Sheriff.Protocol;

[JsonConverter(typeof(JsonStringEnumConverter<GamePhase>))]
public enum GamePhase { Waiting, Market, Packing, Inspection }

public record PlayerState(string Nickname, int Coins, bool IsSheriff,
    bool HasSubmittedBag, bool HasBeenInspected);

public record GameState(int Round, GamePhase Phase, int YourIndex, int? ActiveIndex,
    PlayerState[] Players);

public record Score(int PlayerIndex, string Nickname, int Coins, int GoodsValue,
    int LegalCount, int ContrabandCount, bool IsWinner)
{
    public int Total => Coins + GoodsValue;
}

public record GameResult(int YourIndex, Score[] Standings)
{
    public const int RoundLimit = 8;
}
