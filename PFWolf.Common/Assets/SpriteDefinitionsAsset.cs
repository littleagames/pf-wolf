namespace PFWolf.Assets;

/// <summary>
/// spritedefs/ (every pack's) or spritedefs/{pack}/ (one pack's, over the shared): how sprites
/// are drawn, as written:
/// <code>
/// scales:
///   GARD: 2       # every frame of the GARD sprite (its 4-letter name): 128x128 drawn as 64x64
///   CHANA0: 4     # one frame, which wins over its sprite's: 256x256 drawn as 64x64
/// </code>
/// A scale is how many of the sprite's pixels make one of the game's (a 64th of a tile), for
/// sharper sprites drawn the size of the game's own. Any number above 0; a sprite listed nowhere
/// is 1. AssetManager stamps it on each sprite as <see cref="SpriteAsset.Scale"/> once every
/// asset is loaded. docs/dev/hires-textures-plan.md, Sprites.
/// </summary>
public record SpriteDefinitionsAsset : Asset
{
    /// <summary>Scales by frame name (GARDA1) or sprite name (GARD), as written: checked when stamped</summary>
    public Dictionary<string, string> Scales { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The YAML's shape: a scales: block of names to numbers</summary>
    public class Yaml
    {
        /// <summary>
        /// How many of a sprite's pixels make one of the game's (a 64th of a tile), by frame name
        /// (GARDA1) or by the sprite's 4 letters (GARD), the frame's own winning: 2 draws a
        /// 128x128 sprite the size of a 64x64 one, twice as sharp. Any number above 0; a sprite
        /// listed nowhere is 1. Its offset (grAb) is in its own pixels; one with none stands on
        /// (32, 64) times its scale.
        /// </summary>
        public Dictionary<string, string>? Scales { get; set; }
    }

    public static SpriteDefinitionsAsset From(Yaml? yaml)
    {
        var asset = new SpriteDefinitionsAsset();
        foreach (var (name, scale) in yaml?.Scales ?? [])
            asset.Scales[name.Trim()] = scale ?? "";
        return asset;
    }

    /// <summary>A scale as written, or null when it isn't a number above 0</summary>
    public static double? ParseScale(string text)
        => double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var scale)
           && scale > 0 && double.IsFinite(scale) ? scale : null;

    /// <summary>The scale for a sprite of this name: its own entry, else its 4-letter sprite name's; null for none</summary>
    public static string? EntryFor(IReadOnlyDictionary<string, string> scales, string spriteName)
    {
        if (scales.ContainsKey(spriteName))
            return spriteName;
        if (spriteName.Length > 4 && scales.ContainsKey(spriteName[..4]))
            return spriteName[..4];
        return null;
    }
}
