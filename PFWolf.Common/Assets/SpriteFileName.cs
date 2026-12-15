using System.Diagnostics.CodeAnalysis;

namespace PFWolf.Assets;

/// <summary>
/// The sprites a file in sprites/ gives. One named for a single view ("GARDA2") gives that. One
/// named for two ("GARDA2A8"), as Doom's sprites are, gives the first as it's drawn and the second
/// mirrored, so a sprite that's the same from both sides needs 5 pictures for its 8 views
/// (A1, A2A8, A3A7, A4A6, A5).
/// </summary>
public static class SpriteFileName
{
    // The sprite's 4 letters, then a frame letter and a view for each of the two
    private const int SpriteLength = 4, PairLength = SpriteLength + 4;

    /// <summary>
    /// The two sprites a file's name (without its extension) gives: "GARDA2A8" is GARDA2, and
    /// GARDA8 mirrored. False for any other name, which is one sprite's own.
    /// </summary>
    public static bool TrySplit(string name, [NotNullWhen(true)] out string? drawn, [NotNullWhen(true)] out string? mirrored)
    {
        drawn = mirrored = null;
        if (name.Length != PairLength || !IsView(name, SpriteLength) || !IsView(name, SpriteLength + 2))
            return false;

        var sprite = name[..SpriteLength];
        var first = sprite + name.Substring(SpriteLength, 2);
        var second = sprite + name.Substring(SpriteLength + 2, 2);
        if (first.Equals(second, StringComparison.OrdinalIgnoreCase))
            return false;       // twice the same one isn't a pair

        (drawn, mirrored) = (first, second);
        return true;
    }

    // A frame's letter and its view: 1 to 8, or 0 for the same from every side
    private static bool IsView(string name, int at) => char.IsAsciiLetter(name[at]) && name[at + 1] is >= '0' and <= '8';
}
