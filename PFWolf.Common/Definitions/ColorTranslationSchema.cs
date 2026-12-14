using PFWolf.Assets;

namespace PFWolf.Definitions;

/// <summary>
/// translations.yaml's sprite color translations: each a list of ranges (TranslationTable says
/// how one is written), and what's wrong with one as the game reads it
/// </summary>
public static class ColorTranslationSchema
{
    private const string RangeDescription =
        "A range: \"208:223=144:159\" recolors those palette indices onto these, spread evenly; "
        + "\"208:223=[255,0,0]:[64,0,0]\" (or \"#FF0000:#400000\") onto a gradient between two colors; "
        + "\"1:254=%[0,0,0]:[2,0,0]\" desaturates them, each one's lightness picking the color between the two (0 to 2 each). "
        + "Ending \"below 10\", it recolors only from 10 rows below the sprite's top (a guard's uniform, not his face).";

    /// <summary>A translation's one field: its ranges, a row each</summary>
    public static FieldSchema Translation(string name) => FieldSchema.List(name,
        "Its ranges, applied in order, each from the palette's own colors (not what an earlier range made of them). None: the sprite's own colors.",
        FieldSchema.Value("range", FieldType.Text, RangeDescription), inline: false);

    // Every index grey, for reading ranges without a game palette
    private static readonly PaletteColor[] Greys = [.. Enumerable.Range(0, 256).Select(i => new PaletteColor((byte)i, (byte)i, (byte)i))];

    /// <summary>
    /// What the game would say of a translation's ranges: each it can't read, and leaves out with a
    /// warning. Empty when they all read.
    /// </summary>
    public static List<string> Problems(string name, IEnumerable<string?> ranges)
    {
        var warnings = new List<string>();
        TranslationTable.BuildTranslation(ranges.Select(range => range ?? ""), Greys, name, warnings);
        return warnings;
    }

    /// <summary>How many of the palette's indices the ranges recolor, and whether some only from a row down</summary>
    public static (int Recolored, bool Banded) Summary(IEnumerable<string> ranges, IReadOnlyList<PaletteColor> palette)
    {
        var translation = TranslationTable.BuildTranslation(ranges, palette.Count > 0 ? palette : Greys, "", []);
        var lowest = translation.Tables[^1];
        return (Enumerable.Range(0, 256).Count(i => lowest[i] != i), translation.IsBanded);
    }
}
