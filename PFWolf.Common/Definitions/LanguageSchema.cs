using System.Text.RegularExpressions;
using PFWolf.Menus;

namespace PFWolf.Definitions;

/// <summary>
/// The language strings: language/en-us.yaml's $NAME keys (shared by every game pack), with the
/// running pack's own language/en-us.yaml over them. Menus, messages, labels, game-info and
/// scripts give a $NAME in place of their text (LanguageStrings.Translate).
/// </summary>
public static partial class LanguageSchema
{
    /// <summary>The one language the game reads</summary>
    public const string Language = "en-us";

    /// <summary>A string: its text, over as many lines as it takes</summary>
    public static FieldSchema String(string key) => FieldSchema.Lines(key,
        $"The text shown wherever {key} is given in place of text. Enter breaks the line, as the game does; "
        + $"{{YESBUTTONNAME}} and {{NOBUTTONNAME}} become the confirm keys ({LanguageStrings.YesButtonName} and {LanguageStrings.NoButtonName}).");

    /// <summary>Whether text names a string: only a $NAME is looked up (anything else is shown as it is)</summary>
    public static bool IsKey(string name) => KeyPattern().Match(name) is { Success: true, Index: 0 } match && match.Length == name.Length;

    /// <summary>What's wrong with a new string's name, or null</summary>
    public static string? CheckName(string name)
        => IsKey(name) ? null : "A $ and then letters, digits or _ (as $MENU_QUIT)";

    /// <summary>Every $NAME some text names, each once</summary>
    public static IEnumerable<string> KeysIn(string text)
        => KeyPattern().Matches(text).Select(match => match.Value).Distinct(StringComparer.Ordinal);

    [GeneratedRegex(@"\$[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex KeyPattern();
}
