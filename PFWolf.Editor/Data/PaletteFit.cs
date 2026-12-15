using PFWolf.Assets;
using PFWolf.Editor.Editing;
using PFWolf.Editor.Rendering;
using PFWolf.Loaders;

namespace PFWolf.Editor.Data;

/// <summary>
/// How a picture file's colors fare in the game palette, when some aren't in it: the game draws
/// those in the nearest the palette has, so shades can run together (a sprite drawn in Spear's
/// palette loses its two darkest greens in Wolf3D's).
/// </summary>
/// <param name="Colors">How many colors the picture shows</param>
/// <param name="Missing">How many of them the game palette hasn't</param>
/// <param name="DrawnAs">How many colors are left of them as the game draws it</param>
/// <param name="ByNumber">Whether the file is read by its color numbers, not by its colors (an 8-bit
/// BMP wall, flat or picture): the missing ones show as whatever the game palette has there</param>
/// <param name="Fits">Another palette that has every color of the picture, if there's one</param>
/// <param name="FitColors">The missing colors as that palette has them, by number</param>
public sealed record PaletteFit(int Colors, int Missing, int DrawnAs, bool ByNumber, string? Fits, IReadOnlyList<(int Index, PaletteColor Color)> FitColors)
{
    // A VGA palette's 6-bit values are written as value * 4 by some programs and value * 255 / 63
    // by others, up to 3 apart: the same color
    private const int Tolerance = 3;

    private const byte OpaqueAlpha = 128;

    /// <summary>
    /// Checks a PNG or BMP against the game palette; null when it has all its colors (or the file
    /// isn't one that can be checked). <paramref name="others"/> are palettes it may have been drawn in.
    /// </summary>
    public static PaletteFit? Check(ArtKind kind, byte[] data, IReadOnlyList<PaletteColor> palette, IEnumerable<(string Name, PaletteColor[] Colors)> others)
    {
        var image = ImageDecoder.Decode(data);
        // Sprites are matched by color whatever the file; a BMP of another kind is read by number
        bool byNumber = kind != ArtKind.Sprite && !PngFile.IsPng(data);
        byte[]? numbers = null;
        if (byNumber)
        {
            if (BitConverter.ToInt16(data, 28) != 8)
                return null;
            numbers = BmpGraphicDataLoader.Load(new MemoryStream(data)).RawData;
        }

        // Each color shown, with the palette entry it's drawn in
        var drawn = new Dictionary<(int Rgb, int Number), int>();
        for (int i = 0; i < image.Width * image.Height; i++)
        {
            byte r = image.Pixels[i * 4], g = image.Pixels[i * 4 + 1], b = image.Pixels[i * 4 + 2];
            if (image.Pixels[i * 4 + 3] < OpaqueAlpha || kind == ArtKind.Sprite && (r, g, b) == (152, 0, 136))
                continue;   // see-through
            if (kind == ArtKind.Flat && numbers?[i] == ArtCache.FlatMask)
                continue;   // see-through, whatever color the file has there
            var key = (r << 16 | g << 8 | b, numbers?[i] ?? -1);
            if (!drawn.ContainsKey(key))
                drawn[key] = numbers?[i] ?? PaletteCatalog.Closest(palette, r, g, b);
        }

        // Colors the palette has count once for each entry, however the file rounds them
        var kept = drawn.Where(color => Same(color.Key.Rgb, palette[color.Value])).Select(color => color.Value).ToHashSet();
        var missing = drawn.Where(color => !Same(color.Key.Rgb, palette[color.Value])).Select(color => color.Key.Rgb).Distinct().ToList();
        if (missing.Count == 0)
            return null;

        // Of the palettes with every color, the one most like the game's
        var fit = others
            .Where(other => drawn.Keys.All(color => IndexIn(other.Colors, color.Rgb) >= 0))
            .OrderBy(other => other.Colors.Where((color, i) => i < palette.Count && !color.Equals(palette[i])).Count())
            .FirstOrDefault();
        var fitColors = fit.Colors == null ? [] : missing.Select(rgb => IndexIn(fit.Colors, rgb)).Distinct().Order()
            .Select(index => (index, fit.Colors[index])).ToList();
        return new PaletteFit(kept.Count + missing.Count, missing.Count, drawn.Values.Distinct().Count(), byNumber, fit.Name, fitColors);
    }

    private static bool Same(int rgb, PaletteColor color)
        => Math.Abs((rgb >> 16 & 0xFF) - color.Red) <= Tolerance && Math.Abs((rgb >> 8 & 0xFF) - color.Green) <= Tolerance && Math.Abs((rgb & 0xFF) - color.Blue) <= Tolerance;

    private static int IndexIn(PaletteColor[] colors, int rgb)
    {
        int index = PaletteCatalog.Closest(colors, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return index < colors.Length && Same(rgb, colors[index]) ? index : -1;
    }

    /// <summary>"2 of its 28 colors aren't in WOLFPAL", for a status line</summary>
    public string Short(string gamePalette) => $"{Missing} of its {Colors} colors {(Missing == 1 ? "isn't" : "aren't")} in {gamePalette}";

    /// <summary>What happens to the colors of these pictures, and what would keep them; null when there are none</summary>
    public static string? Describe(IReadOnlyList<(string Name, PaletteFit Fit)> pictures, string gamePalette)
    {
        if (pictures.Count == 0)
            return null;

        const int most = 6;
        var lines = pictures.Take(most).Select(picture => $"{picture.Name}: {picture.Fit.Short(gamePalette)}, the game palette. "
            + (picture.Fit.ByNumber
                ? "A BMP is read by its color numbers, so they show as other colors: save it as a PNG to have them matched."
                : picture.Fit.DrawnAs < picture.Fit.Colors
                    ? $"The nearest it has are used, leaving {picture.Fit.DrawnAs}."
                    : "The nearest it has are used.")).ToList();
        if (pictures.Count > most)
            lines.Add($"…and {pictures.Count - most} more");

        // Where they were drawn, when one palette has every color of them all
        if (pictures[0].Fit.Fits is { } fits && pictures.All(picture => picture.Fit.Fits == fits))
        {
            var colors = pictures.SelectMany(picture => picture.Fit.FitColors).DistinctBy(color => color.Index).OrderBy(color => color.Index).ToList();
            var all = pictures.Count == 1 ? "All its colors are in" : "All their colors are in";
            lines.Add(colors.Count <= 8
                ? $"{all} {fits}. To keep them, set these colors of {gamePalette} in Palettes (F9): "
                  + $"{string.Join(", ", colors.Select(color => $"{color.Index} to {PaletteCatalog.Hex(color.Color)}"))}. Everything drawn in {(colors.Count == 1 ? "it" : "them")} changes too."
                : $"{all} {fits}.");
        }
        return string.Join("\n", lines);
    }
}
