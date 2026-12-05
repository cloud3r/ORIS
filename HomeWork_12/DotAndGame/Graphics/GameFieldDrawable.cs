using DotAndGame.Shared;
using Microsoft.Maui.Graphics;

namespace DotAndGame.Graphics;

public class GameFieldDrawable : IDrawable
{
    private const float PointRadius = 5;

    private readonly Dictionary<string, Color> _colorCache = new();

    public List<GamePoint> Points { get; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        canvas.StrokeColor = Colors.LightGray;
        canvas.StrokeSize = 1;
        canvas.DrawRectangle(
            dirtyRect.X + 0.5f,
            dirtyRect.Y + 0.5f,
            dirtyRect.Width - 1,
            dirtyRect.Height - 1);

        foreach (GamePoint point in Points)
        {
            float x = point.X * dirtyRect.Width;
            float y = point.Y * dirtyRect.Height;

            canvas.FillColor = GetColor(point.Color);
            canvas.FillCircle(x, y, PointRadius);
        }
    }

    private Color GetColor(string hex)
    {
        if (!_colorCache.TryGetValue(hex, out Color? color))
        {
            color = ColorHelper.Parse(hex);
            _colorCache[hex] = color;
        }

        return color;
    }
}
