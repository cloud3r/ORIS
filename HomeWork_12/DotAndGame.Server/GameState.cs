using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed record GameSnapshot(List<Player> Players, List<GamePoint> Points);

public class GameState
{
    public const int MaxNameLength = 24;

    /// <summary>Базовая палитра игроков.</summary>
    public static readonly IReadOnlyList<string> Palette =
    [
        "#E74C3C",
        "#3498DB",
        "#2ECC71",
        "#9B59B6",
        "#F39C12", 
        "#1ABC9C" 
    ];

    private readonly object _sync = new();
    private readonly List<Player> _players = new();
    private readonly List<GamePoint> _points = new();
    
    public int PlayerCount
    {
        get { lock (_sync) { return _players.Count; } }
    }
    
    public int PointCount
    {
        get { lock (_sync) { return _points.Count; } }
    }
    
    public static string? NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        name = name.Trim();

        return name.Length > MaxNameLength ? name[..MaxNameLength] : name;
    }
    
    public Player AddPlayer(string name)
    {
        string? normalized = NormalizeName(name);

        if (normalized == null)
            throw new ArgumentException("Имя игрока не может быть пустым.", nameof(name));

        lock (_sync)
        {
            var player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = normalized,
                Color = AssignColor()
            };

            _players.Add(player);

            return Clone(player);
        }
    }
    
    public bool RemovePlayer(string playerId)
    {
        lock (_sync)
        {
            int index = _players.FindIndex(p => p.Id == playerId);

            if (index < 0)
                return false;

            _players.RemoveAt(index);

            if (_players.Count == 0)
                _points.Clear();

            return true;
        }
    }
    
    public GamePoint? AddPoint(string playerId, float x, float y)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) ||
            x < 0 || x > 1 || y < 0 || y > 1)
        {
            return null;
        }

        lock (_sync)
        {
            Player? player = _players.Find(p => p.Id == playerId);

            if (player == null)
                return null;

            var point = new GamePoint
            {
                X = x,
                Y = y,
                PlayerId = player.Id,
                Color = player.Color
            };

            _points.Add(point);

            return Clone(point);
        }
    }
    
    public GameSnapshot GetSnapshot()
    {
        lock (_sync)
        {
            return new GameSnapshot(
                _players.Select(Clone).ToList(),
                _points.Select(Clone).ToList());
        }
    }
    
    private string AssignColor()
    {
        var activeColors = new HashSet<string>(
            _players.Select(p => p.Color),
            StringComparer.OrdinalIgnoreCase);

        var usedByPoints = new HashSet<string>(
            _points.Select(p => p.Color),
            StringComparer.OrdinalIgnoreCase);


        foreach (string color in Palette)
        {
            if (!activeColors.Contains(color) && !usedByPoints.Contains(color))
                return color;
        }
        
        foreach (string color in Palette)
        {
            if (!activeColors.Contains(color))
                return color;
        }
        
        for (int i = 0; ; i++)
        {
            string color = GenerateColor(i);

            if (!activeColors.Contains(color) && !usedByPoints.Contains(color))
                return color;
        }
    }
    
    private static string GenerateColor(int index)
    {
        double hue = index * 137.508 % 360.0;

        return HslToHex(hue, 0.65, 0.50);
    }

    private static string HslToHex(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h / 60.0 % 2 - 1));
        double m = l - c / 2;

        (double r, double g, double b) = (int)(h / 60) switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x)
        };

        static int ToByte(double v) => (int)Math.Round(v * 255);

        return $"#{ToByte(r + m):X2}{ToByte(g + m):X2}{ToByte(b + m):X2}";
    }

    private static Player Clone(Player p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Color = p.Color
    };

    private static GamePoint Clone(GamePoint p) => new()
    {
        X = p.X,
        Y = p.Y,
        PlayerId = p.PlayerId,
        Color = p.Color
    };
}
