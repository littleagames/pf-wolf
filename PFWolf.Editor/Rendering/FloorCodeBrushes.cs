using Avalonia.Media;
using PFWolf.Editor.Data;

namespace PFWolf.Editor.Rendering;

/// <summary>
/// The floor codes' colors, the same on the map and in the palette: areas spread over the hues so
/// neighbouring numbers look different, the special codes a strong color each
/// </summary>
public static class FloorCodeBrushes
{
    /// <summary>The map's plain floor, which the colors go over</summary>
    public static readonly Color FloorColor = Color.FromRgb(56, 56, 60);

    private static readonly Dictionary<FloorMark, IBrush> Tints = [];
    private static readonly Dictionary<FloorMark, IBrush> Swatches = [];

    /// <summary>A code's see-through color, for over the floor or its flat</summary>
    public static IBrush Tint(FloorMark mark)
    {
        if (!Tints.TryGetValue(mark, out var brush))
            Tints[mark] = brush = new SolidColorBrush(TintColor(mark));
        return brush;
    }

    /// <summary>The color a code's tiles come out as on the plain floor</summary>
    public static IBrush Swatch(FloorMark mark)
    {
        if (!Swatches.TryGetValue(mark, out var brush))
        {
            var tint = TintColor(mark);
            byte Over(byte under, byte over) => (byte)(under + (over - under) * tint.A / 255);
            Swatches[mark] = brush = new SolidColorBrush(Color.FromRgb(Over(FloorColor.R, tint.R), Over(FloorColor.G, tint.G), Over(FloorColor.B, tint.B)));
        }
        return brush;
    }

    public static Color TintColor(FloorMark mark) => mark.Kind switch
    {
        FloorMarkKind.Ambush => Color.FromArgb(220, 200, 30, 30),
        FloorMarkKind.SecretExit => Color.FromArgb(220, 20, 170, 80),
        FloorMarkKind.Trigger => Color.FromArgb(220, 225, 120, 10),
        FloorMarkKind.EnemyCode => Color.FromArgb(220, 150, 50, 210),
        _ => AreaColor(mark.Area ?? 0),
    };

    private static Color AreaColor(int area)
    {
        // Golden-ratio steps round the hues, in three strengths so far-apart numbers that land on
        // nearly the same hue still differ
        double hue = (area * 0.618034 + 0.55) % 1.0 * 360;
        var (saturation, value) = (area % 3) switch
        {
            0 => (0.75, 0.9),
            1 => (0.45, 1.0),
            _ => (0.9, 0.6),
        };
        var color = HsvColor.ToRgb(hue, saturation, value);
        return Color.FromArgb(130, color.R, color.G, color.B);
    }
}
