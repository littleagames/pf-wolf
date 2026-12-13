namespace PFWolf.Editor.Definitions;

/// <summary>
/// A kind of file the game reads that the definitions window has no page of fields for yet
/// (the status bar, the message styles, the menus...): listed dimmed in its group, it opens its
/// file in YAML files
/// </summary>
/// <param name="Title">As the sidebar lists it</param>
/// <param name="Group">The sidebar group it's listed in (a heading's title)</param>
/// <param name="ToolTip">What it is</param>
/// <param name="Filter">What YAML files is filtered by to list its files (a part of their paths)</param>
/// <param name="Matches">Whether a file is one of them, by the path it loads as (YamlFileTypes.LoadedPath) and the packs the game's made of</param>
public sealed record UnpagedFile(string Title, string Group, string ToolTip, string Filter, Func<string, IReadOnlyList<string>, bool> Matches)
{
    /// <summary>A game pack's own file (gamepacks/{pack}/name), one of <paramref name="names"/></summary>
    private static Func<string, IReadOnlyList<string>, bool> PackFile(params string[] names)
        => (path, packs) => packs.Any(pack => names.Any(name => path.Equals($"gamepacks/{pack}/{name}", StringComparison.OrdinalIgnoreCase)));

    /// <summary>Every kind with no page yet, in the sidebar's order within each group</summary>
    public static IReadOnlyList<UnpagedFile> All { get; } =
    [
        new("Language strings", "Game", "language/: the game's words by name, in each language (YAML files: no page of fields yet)", "language",
            (path, packs) => path.StartsWith("language/", StringComparison.OrdinalIgnoreCase)
                             || packs.Any(pack => path.StartsWith($"gamepacks/{pack}/language/", StringComparison.OrdinalIgnoreCase))),
        new("Aliases", "Game", "alias.yaml: names for data file chunks the game reaches by number (the help and end texts' pictures) (YAML files: no page of fields yet)", "alias", PackFile("alias.yaml")),
        new("Data file names", "Game", "raw-data-map.yaml: the names the data files' walls, sprites, pictures and sounds go by, in chunk order (YAML files: no page of fields yet)", "raw-data-map",
            PackFile("raw-data-map.yaml")),
        new("Sounds", "Game", "sound-seq.yaml: sound sequences, for doors, lifts and ambience (YAML files: no page of fields yet)", "sound-seq",
            (path, packs) => PackFile("sound-seq.yaml")(path, packs)
                             || path.StartsWith("sounds/", StringComparison.OrdinalIgnoreCase) && path.Contains("sound-seq", StringComparison.OrdinalIgnoreCase)),
        new("Color translations", "Pictures", "translations.yaml: color swaps for sprites (a faction's, a player's) (YAML files: no page of fields yet)",
            "translations", PackFile("translations.yaml")),
        new("Menus", "Text and screens", "menudefs: the menus (the menu window, Resources → Menus…, draws and edits them)", "menudefs/",
            (path, _) => path.StartsWith("menudefs/", StringComparison.OrdinalIgnoreCase)),
        new("Status bar", "Text and screens", "statusbar.yaml and statusbar-fullscreen.yaml: the status bar's parts and where each is drawn (YAML files: no page of fields yet)",
            "statusbar", PackFile("statusbar.yaml", "statusbar-fullscreen.yaml")),
        new("HUD messages", "Text and screens", "hud-messages.yaml: how pickup, lock and obituary messages look (YAML files: no page of fields yet)",
            "hud-messages", PackFile("hud-messages.yaml")),
        new("Intermission", "Text and screens", "intermission.yaml: the screen between levels (YAML files: no page of fields yet)", "intermission",
            PackFile("intermission.yaml")),
        new("Colors", "Text and screens", "colors.yaml: named colors for the menus, text and intermission screens (YAML files: no page of fields yet)", "colors.yaml",
            PackFile("colors.yaml")),
        new("Movies", "Text and screens", "movies.yaml: Blake Stone's movies, picture by picture (YAML files: no page of fields yet)", "movies",
            PackFile("movies.yaml")),
    ];
}
