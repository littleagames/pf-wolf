namespace PFWolf.Definitions;

/// <summary>
/// colors.yaml's named colors: what the engine uses the ones it names itself for, and each one's
/// field. Every other name is the pack's own, for menus, texts, Lua and definitions to use.
/// </summary>
public static class ColorsSchema
{
    /// <summary>A multiplayer player color's prefix: player-green and the rest</summary>
    public const string PlayerPrefix = "player-";

    private static readonly Dictionary<string, string> Uses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BORDCOLOR"] = "The menus' screen behind their boxes (Wolf3D's red); behind a new high score's name as it's typed",
        ["BORD2COLOR"] = "Menu boxes' lit edge (the second border)",
        ["DEACTIVE"] = "Menu items that can't be picked, and menu boxes' dark edge",
        ["BKGDCOLOR"] = "Menu boxes' fill and the menus' background; text drawn without a background color of its own",
        ["STRIPE"] = "The line under the menus' title band (game-info's menu stripe line-color)",
        ["MENUBACK"] = "What Blake Stone's menus clear the LINC terminal with (its menudefs' Background and Fill)",
        ["READCOLOR"] = "Menu text that's read rather than picked: a setting's value, a heading",
        ["READHCOLOR"] = "Menu text that's read, highlighted",
        ["VIEWCOLOR"] = "Round the view when it's smaller than the screen, and the level-end screen's background",
        ["TEXTCOLOR"] = "Menu items",
        ["HIGHLIGHT"] = "The menu item picked; the console's text",
        ["FIRSTCOLOR"] = "The Get Psyched loading bar's lit line",
        ["SECONDCOLOR"] = "The Get Psyched loading bar",
        ["BACKCOLOR"] = "The Read This! / help text pages' background (game-info's text-pages background)",
        ["FILLCOLOR"] = "Kept from Wolf3D's signon screen (its hardware boxes); the engine doesn't draw them",
        ["AutomapBackground"] = "The automap's background",
        ["AutomapWall"] = "The automap's walls",
        ["AutomapDoor"] = "The automap's doors",
        ["AutomapPlayer"] = "The player's arrow on the automap",
        ["AutomapEnemy"] = "Enemies on the automap",
        ["AutomapAlly"] = "Allies (followers, other players) on the automap",
        ["AutomapCorpse"] = "Bodies on the automap",
        ["AutomapItem"] = "Items on the automap",
        ["AutomapDecor"] = "Decorations on the automap",
        ["AutomapWallSprite"] = "Wall sprites on the automap",
        ["AutomapGrid"] = "The automap's grid",
        ["AutomapDrop"] = "A drop on the automap: floor below the player's story",
        ["AutomapOverhead"] = "A block overhead on the automap",
        ["AutomapTitle"] = "The automap's title (the level's name)",
        ["AutomapStats"] = "The automap's kills, secrets and treasure",
    };

    /// <summary>The names the engine draws in itself, with what each is for</summary>
    public static IReadOnlyDictionary<string, string> EngineUses => Uses;

    /// <summary>What the engine uses a color for, or null for a name of the pack's own</summary>
    public static string? UseOf(string name)
    {
        if (Uses.TryGetValue(name, out var use))
            return use;
        if (name.StartsWith(PlayerPrefix, StringComparison.OrdinalIgnoreCase) && name.Length > PlayerPrefix.Length)
            return $"The multiplayer player color {name[PlayerPrefix.Length..]} (game-info player-colors), and its team's text";
        return null;
    }

    /// <summary>A color's one field: its #RRGGBB</summary>
    public static FieldSchema Color(string name) => FieldSchema.Value(name, FieldType.Text,
        "#RRGGBB (or #RRGGBBAA): the game draws the closest of its palette's colors. A color field anywhere (menus, texts, fonts, definitions, Lua) can name it.");

    /// <summary>
    /// What's wrong with a color as written, or null when it reads as the game reads it
    /// (Color.FromHexRGBA: #RRGGBB or #RRGGBBAA, the # optional). One that doesn't stops the
    /// game loading.
    /// </summary>
    public static string? Check(string name, string? value)
    {
        var hex = (value ?? "").TrimStart('#');
        return hex.Length is 6 or 8 && hex.All(Uri.IsHexDigit)
            ? null
            : $"{name}: '{value}' isn't a #RRGGBB color";
    }
}
