using Microsoft.Maui.Graphics;

namespace DotAndGame.Graphics;

public static class ColorHelper
{
    public static Color Parse(string? hex)
    {
        if (hex is { Length: 7 } &&
            hex[0] == '#' &&
            hex.Skip(1).All(Uri.IsHexDigit))
        {
            return Color.FromArgb(hex);
        }

        return Colors.Black;
    }
}
