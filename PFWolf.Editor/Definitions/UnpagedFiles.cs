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
/// <param name="Window">Another window of the editor's that edits them, opened as well when it's picked (DefinitionsViewModel.OpenWindow)</param>
public sealed record UnpagedFile(string Title, string Group, string ToolTip, string Filter, Func<string, IReadOnlyList<string>, bool> Matches, string? Window = null)
{
    /// <summary>A game pack's own file (gamepacks/{pack}/name), one of <paramref name="names"/></summary>
    private static Func<string, IReadOnlyList<string>, bool> PackFile(params string[] names)
        => (path, packs) => packs.Any(pack => names.Any(name => path.Equals($"gamepacks/{pack}/{name}", StringComparison.OrdinalIgnoreCase)));

    /// <summary>Every kind with no page yet, in the sidebar's order within each group</summary>
    public static IReadOnlyList<UnpagedFile> All { get; } =
    [
        new("Aliases", "Game", "alias.yaml: names for data file chunks the game reaches by number (the help and end texts' pictures) (YAML files: no page of fields yet)", "alias", PackFile("alias.yaml")),
        new("Data file names", "Game", "raw-data-map.yaml: the names the data files' walls, sprites, pictures and sounds go by, in chunk order (YAML files: no page of fields yet)", "raw-data-map",
            PackFile("raw-data-map.yaml")),
        new("Menus", "Text and screens", "menudefs: the menus. Picking it opens the menu window (Resources → Menus…), which draws and edits them, and lists their files here", "menudefs/",
            (path, _) => path.StartsWith("menudefs/", StringComparison.OrdinalIgnoreCase), Window: "menus"),
    ];
}
