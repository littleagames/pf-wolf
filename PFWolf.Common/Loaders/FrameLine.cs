using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace PFWolf.Loaders;

/// <summary>
/// An actordefs frame written on one line, as DECORATE writes it: SPRITE LETTERS TICS and any
/// modifiers after (`TNT1 A -1`, `GARD IJK 15`, `MISL A 4 bright`). It stands for
/// `{ sprite: SPRITE, frames: [each letter], tics-per-frame: TICS, modifiers: [...] }`. A state
/// entry can be one on its own, or the `frame:` of an entry that has more (think, action...).
/// The game (StateDataNodeDeserializer) and the editor (StateFrames) both read it here.
/// </summary>
public sealed record FrameLine(string Sprite, string Letters, string Tics, IReadOnlyList<string> Modifiers)
{
    /// <summary>The usual form, for messages: SPRITE LETTERS TICS [MODIFIER ...]</summary>
    public const string Form = "SPRITE LETTERS TICS [MODIFIER ...], as TNT1 A -1";

    /// <summary>One frame letter each</summary>
    public List<string> FrameLetters => [.. Letters.Select(letter => letter.ToString())];

    /// <summary>Its tics-per-frame</summary>
    public float TicsPerFrame => float.Parse(Tics, NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>The text's words, split on spaces and tabs</summary>
    public static string[] Words(string text) =>
        text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Whether the text is more than one word: a frame line (or a bad one) rather than a letter or a marker</summary>
    public static bool IsLine(string text) => Words(text).Length > 1;

    public static bool TryParse(string text, [NotNullWhen(true)] out FrameLine? line, out string error)
    {
        line = null;
        var words = Words(text);
        if (words.Length < 3)
        {
            error = $"a frame line is {Form}";
            return false;
        }
        if (!float.TryParse(words[2], NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            error = $"its tics ({words[2]}) aren't a number; a frame line is {Form}";
            return false;
        }

        line = new FrameLine(words[0], words[1], words[2], words[3..]);
        error = "";
        return true;
    }

    /// <summary>
    /// `goto State` written as a line: the state's name. False for anything not starting with
    /// goto; <paramref name="error"/> says what's wrong with one that does but isn't goto and one name.
    /// </summary>
    public static bool TryParseGoto(string text, [NotNullWhen(true)] out string? state, out string error)
    {
        state = null;
        error = "";
        var words = Words(text);
        if (words.Length == 0 || !words[0].Equals("goto", StringComparison.OrdinalIgnoreCase))
            return false;
        if (words.Length != 2)
        {
            error = "goto takes one state name, as goto Chase";
            return false;
        }
        state = words[1];
        return true;
    }

    /// <summary>It written back as a line</summary>
    public string Format() => string.Join(' ', [Sprite, Letters, Tics, .. Modifiers]);

    public override string ToString() => Format();
}
