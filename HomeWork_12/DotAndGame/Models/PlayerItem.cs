using DotAndGame.Graphics;
using DotAndGame.Shared;
using Microsoft.Maui.Graphics;

namespace DotAndGame.Models;

public class PlayerItem
{
    public PlayerItem(Player player, bool isCurrent)
    {
        Id = player.Id;
        Name = player.Name;
        Color = ColorHelper.Parse(player.Color);
        IsCurrent = isCurrent;
    }

    public string Id { get; }

    public string Name { get; }

    public Color Color { get; }

    public bool IsCurrent { get; }

    public string DisplayName => IsCurrent ? $"{Name} (вы)" : Name;
}
