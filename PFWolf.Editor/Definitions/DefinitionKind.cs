using PFWolf.Assets.Sounds;
using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.Loaders;
using YamlDotNet.Core;

namespace PFWolf.Editor.Definitions;

/// <summary>The definitions the editor edits, each a set of YAML files merged as the game merges them</summary>
public enum DefinitionKind
{
    /// <summary>The game pack's game-info.yaml (a mod's at its root): episodes, skills, levels, screens</summary>
    GameInfo,

    /// <summary>gamepacks/gamepack-info.yaml, the releases; a mod's root gamepack-info.yaml adds games</summary>
    GamePackInfo,

    /// <summary>actordefs/: the actor classes</summary>
    Actors,

    /// <summary>mapdefs/: what each map value is (walls, doors, things, floors...)</summary>
    MapDefs,

    /// <summary>animdefs/: animated textures and pictures</summary>
    Animations,

    /// <summary>The game pack's factions.yaml (a mod's at its root): the sides actors are on, and how each treats the others</summary>
    Factions,

    /// <summary>graphicdefs/: pictures cut out of sprites, walls and other pictures</summary>
    Graphics,

    /// <summary>The game pack's elevator.yaml (a mod's at its root): Blake Stone's floor-select panel and Planet Strike's teleporter map</summary>
    Elevator,

    /// <summary>The game pack's presenter.yaml (a mod's at its root): the text presenter's fonts, shapes and sounds, the message box and the briefing window</summary>
    Presenter,

    /// <summary>The game pack's particles.yaml (a mod's at its root): the particle types and emitters</summary>
    Particles,

    /// <summary>The game pack's fonts.yaml (a mod's at its root): the fonts text is printed in, by name</summary>
    Fonts,

    /// <summary>spritedefs/: sprites' scales (how many of a sprite's pixels make one of the game's), each listed on its own</summary>
    SpriteScales,

    /// <summary>The game pack's statusbar.yaml (a mod's at its root): the status bar's parts, by name, and where each is drawn</summary>
    StatusBar,

    /// <summary>The game pack's hud-messages.yaml (a mod's at its root): the styles messages over the view are shown in, by name</summary>
    HudMessages,

    /// <summary>The game pack's intermission.yaml (a mod's at its root): the level-end screen, and the bonus, victory and death cam screens</summary>
    Intermission,

    /// <summary>The game pack's colors.yaml (a mod's at its root): named #RRGGBB colors, by name</summary>
    Colors,

    /// <summary>The game pack's translations.yaml (a mod's at its root): sprite color translations, by name</summary>
    Translations,

    /// <summary>language/en-us.yaml, shared, and the game pack's own over it (a mod's language/en-us.yaml): the $NAME strings</summary>
    Language,

    /// <summary>The game pack's statusbar-fullscreen.yaml (a mod's at its root): the status bar's parts drawn over a full-screen view</summary>
    FullScreenBar,

    /// <summary>sounds/sound-seq.yaml, with the game pack's own gamepacks/{pack}/sound-seq.yaml over it: the sounds by name</summary>
    Sounds,

    /// <summary>The game pack's movies.yaml (a mod's at its root): how Blake Stone's JAM movies play, by name</summary>
    Movies,
}

public static class DefinitionKinds
{
    public static IReadOnlyList<DefinitionKind> All { get; } = Enum.GetValues<DefinitionKind>();

    public static string Title(DefinitionKind kind) => kind switch
    {
        DefinitionKind.GameInfo => "Game info",
        DefinitionKind.GamePackInfo => "Game packs",
        DefinitionKind.Actors => "Actors",
        DefinitionKind.Animations => "Animations",
        DefinitionKind.Factions => "Factions",
        DefinitionKind.Graphics => "Cropped pictures",
        DefinitionKind.Elevator => "Elevator",
        DefinitionKind.Presenter => "Presenter",
        DefinitionKind.Particles => "Particles",
        DefinitionKind.Fonts => "Fonts",
        DefinitionKind.SpriteScales => "Sprite scales",
        DefinitionKind.StatusBar => "Status bar",
        DefinitionKind.FullScreenBar => "Full-screen bar",
        DefinitionKind.Sounds => "Sounds",
        DefinitionKind.Movies => "Movies",
        DefinitionKind.HudMessages => "HUD messages",
        DefinitionKind.Intermission => "Intermission",
        DefinitionKind.Colors => "Colors",
        DefinitionKind.Translations => "Color translations",
        DefinitionKind.Language => "Language strings",
        _ => "Map definitions",
    };

    /// <summary>
    /// Whether the kind is one file read as one record (game-info, factions, the elevator, the
    /// presenter, the intermission), listed by its sections (its fields), set or not, rather than by entries
    /// </summary>
    public static bool IsSections(DefinitionKind kind)
        => kind is DefinitionKind.GameInfo or DefinitionKind.Factions or DefinitionKind.Elevator or DefinitionKind.Presenter or DefinitionKind.Particles
            or DefinitionKind.Intermission;

    /// <summary>The record a sections kind's file is read as</summary>
    public static Type? SectionsType(DefinitionKind kind) => kind switch
    {
        DefinitionKind.GameInfo => typeof(GameInfoAsset),
        DefinitionKind.Factions => typeof(FactionsAsset),
        DefinitionKind.Elevator => typeof(ElevatorAsset),
        DefinitionKind.Presenter => typeof(PresenterAsset),
        DefinitionKind.Particles => typeof(ParticlesAsset),
        DefinitionKind.Intermission => typeof(IntermissionAsset),
        _ => null,
    };

    /// <summary>The file a mod keeps these in at its root, for the kinds that have one</summary>
    public static string? ModRootFile(DefinitionKind kind) => kind switch
    {
        DefinitionKind.GameInfo => "game-info.yaml",
        DefinitionKind.GamePackInfo => "gamepack-info.yaml",
        DefinitionKind.Factions => "factions.yaml",
        DefinitionKind.Elevator => "elevator.yaml",
        DefinitionKind.Presenter => "presenter.yaml",
        DefinitionKind.Particles => "particles.yaml",
        DefinitionKind.Fonts => "fonts.yaml",
        DefinitionKind.StatusBar => "statusbar.yaml",
        DefinitionKind.FullScreenBar => "statusbar-fullscreen.yaml",
        DefinitionKind.HudMessages => "hud-messages.yaml",
        DefinitionKind.Intermission => "intermission.yaml",
        DefinitionKind.Colors => "colors.yaml",
        DefinitionKind.Translations => "translations.yaml",
        DefinitionKind.Language => $"language/{LanguageSchema.Language}.yaml",
        DefinitionKind.Sounds => "sounds/sound-seq.yaml",
        DefinitionKind.Movies => "movies.yaml",
        _ => null,
    };

    /// <summary>
    /// The layer a mod's file of a kind goes in: a mod's sounds/sound-seq.yaml is laid over the
    /// shared sounds, which a game pack's own replace name by name (and a mod's
    /// gamepacks/{pack}/sound-seq.yaml is laid over those); a mod's others are its game pack's
    /// </summary>
    public static string ModLayer(DefinitionKind kind, string entryPath)
        => kind == DefinitionKind.Sounds && ModPackOf(entryPath) == null ? DefinitionFile.SharedLayer : "";

    /// <summary>
    /// The game pack's asset a game-pack file of a kind loads into ("elevator": blake/elevator),
    /// for the kinds only some games have; null for the rest, which every game has
    /// </summary>
    public static string? PackAsset(DefinitionKind kind) => kind switch
    {
        DefinitionKind.Elevator => "elevator",
        DefinitionKind.Presenter => "presenter",
        DefinitionKind.Intermission => "intermission",
        DefinitionKind.Movies => "movies",
        _ => null,
    };

    /// <summary>The folder a mod keeps these in (its files directly in it), for the kinds that have one</summary>
    public static string? ModFolder(DefinitionKind kind) => kind switch
    {
        DefinitionKind.Actors => "actordefs/",
        DefinitionKind.MapDefs => "mapdefs/",
        DefinitionKind.Animations => "animdefs/",
        DefinitionKind.Graphics => "graphicdefs/",
        DefinitionKind.SpriteScales => "spritedefs/",
        _ => null,
    };

    /// <summary>Whether a mod's file (by its path in the mod) is one of this kind</summary>
    public static bool IsModFile(DefinitionKind kind, string entryPath)
    {
        var path = entryPath.Replace('\\', '/');
        // game-info's parts (game-info/maps.yaml), laid over its game-info.yaml
        if (kind == DefinitionKind.GameInfo && PfWolfPk3Loader.IsGameInfoPart($"gamepacks/pack/{path}"))
            return true;
        if (ModRootFile(kind) is { } root)
            return path.Equals(root, StringComparison.OrdinalIgnoreCase);

        var folder = ModFolder(kind)!;
        return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase)
               && path.IndexOf('/', folder.Length) < 0
               && (path.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".yml", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Whether a mod's file (by its path in the mod) is one of this kind kept for one game only,
    /// in that pack's folder: gamepacks/{pack}/colors.yaml, gamepacks/{pack}/language/en-us.yaml.
    /// Only the kinds a mod keeps at its root (gamepack-info.yaml, the games a mod adds, isn't one).
    /// </summary>
    public static bool IsModPackFile(DefinitionKind kind, string entryPath, string pack)
        => kind != DefinitionKind.GamePackInfo && ModRootFile(kind) is { } root
           && (entryPath.Replace('\\', '/').Equals($"gamepacks/{pack}/{ModPackFile(kind, root)}", StringComparison.OrdinalIgnoreCase)
               || kind == DefinitionKind.GameInfo && PfWolfPk3Loader.IsGameInfoPart(entryPath)
                  && entryPath.Replace('\\', '/').StartsWith($"gamepacks/{pack}/", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A mod's files of a kind in the order the game loads them: game-info's parts after its
    /// game-info.yaml, in name order (PfWolfPk3Loader.PartsLast)
    /// </summary>
    public static IEnumerable<string> InLoadOrder(IEnumerable<string> entryPaths)
    {
        var paths = entryPaths.ToList();
        static bool IsPart(string path) => path.Replace('\\', '/').Split('/') is [.., var folder, _] && folder.Equals("game-info", StringComparison.OrdinalIgnoreCase);
        return paths.Where(path => !IsPart(path)).Concat(paths.Where(IsPart).Order(StringComparer.OrdinalIgnoreCase));
    }

    // The file a mod keeps for one game in gamepacks/{pack}/: its root file's path, but for the
    // sounds, which are sound-seq.yaml there (as in pfwolf.pk3), not sounds/sound-seq.yaml
    private static string ModPackFile(DefinitionKind kind, string root)
        => kind == DefinitionKind.Sounds ? PFWolf.Loaders.PfWolfPk3Loader.PackSoundSeqFile : root;

    /// <summary>The game pack a mod's file is kept for (gamepacks/{pack}/...), or null for one of its root files</summary>
    public static string? ModPackOf(string entryPath)
        => entryPath.Replace('\\', '/').Split('/') is ["gamepacks", var pack, _, ..] ? pack : null;

    /// <summary>
    /// Reads a document as the game reads this kind, throwing what's wrong when it can't (quietly:
    /// nothing goes to the warning log)
    /// </summary>
    public static void Read(DefinitionKind kind, string yaml)
    {
        switch (kind)
        {
            case DefinitionKind.GameInfo:
                YamlDataEntryLoader.DeserializeQuietly<GameInfoAsset>(yaml);
                break;
            case DefinitionKind.GamePackInfo:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, GamePack>>(yaml);
                break;
            case DefinitionKind.Actors:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, ActorData>>(yaml);
                break;
            case DefinitionKind.Animations:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, AnimationDefinition>>(yaml);
                break;
            case DefinitionKind.Graphics:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, GraphicDefinition>>(yaml);
                break;
            case DefinitionKind.Factions:
                YamlDataEntryLoader.DeserializeQuietly<FactionsAsset>(yaml);
                break;
            case DefinitionKind.Elevator:
                YamlDataEntryLoader.DeserializeQuietly<ElevatorAsset>(yaml);
                break;
            case DefinitionKind.Presenter:
                YamlDataEntryLoader.DeserializeQuietly<PresenterAsset>(yaml);
                break;
            case DefinitionKind.Particles:
                YamlDataEntryLoader.DeserializeQuietly<ParticlesAsset>(yaml);
                break;
            case DefinitionKind.Intermission:
                YamlDataEntryLoader.DeserializeQuietly<IntermissionAsset>(yaml);
                break;
            case DefinitionKind.Fonts:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, FontDefinition>>(yaml);
                break;
            case DefinitionKind.StatusBar:
            case DefinitionKind.FullScreenBar:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, StatusBarElement>>(yaml);
                break;
            case DefinitionKind.HudMessages:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, HudMessageStyleDefinition>>(yaml);
                break;
            case DefinitionKind.Colors:
                // A color that doesn't read stops the game loading (PfWolfPk3Loader)
                foreach (var (name, color) in YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, string>>(yaml) ?? [])
                    if (ColorsSchema.Check(name, color) is { } problem)
                        throw new FormatException(problem);
                break;
            case DefinitionKind.Language:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, string>>(yaml);
                break;
            case DefinitionKind.Sounds:
                YamlDataEntryLoader.DeserializeQuietly<SoundSequenceAsset>(yaml);
                break;
            case DefinitionKind.Movies:
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, MovieInfo>>(yaml);
                break;
            case DefinitionKind.Translations:
                // A range that doesn't read is left out with a warning, not the file
                // (TranslationTable): PlanWrite says so of one being saved
                YamlDataEntryLoader.DeserializeQuietly<Dictionary<string, List<string>>>(yaml);
                break;
            case DefinitionKind.SpriteScales:
                // A scale that isn't a number above 0 is left out with a warning, not the file
                // (AssetManager.BuildSpriteScales): CheckScale says so of one being saved
                YamlDataEntryLoader.DeserializeQuietly<SpriteDefinitionsAsset.Yaml>(yaml);
                break;
            default:
                YamlDataEntryLoader.DeserializeQuietly<MapObjectTranslationAsset>(yaml);
                break;
        }
    }

    /// <summary>What's wrong with a sprite's scale as written, or null when it's a number above 0</summary>
    public static string? CheckScale(string name, string? scale)
        => SpriteDefinitionsAsset.ParseScale(scale ?? "") == null ? $"scales: {name}'s scale '{scale}' isn't a number above 0" : null;

    /// <summary>What's wrong reading a document as this kind, or null when it reads</summary>
    public static string? Check(DefinitionKind kind, string yaml)
    {
        try
        {
            Read(kind, yaml);
            return null;
        }
        catch (YamlException e)
        {
            return Describe(e);
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or ArgumentException or InvalidCastException)
        {
            return e.Message;
        }
    }

    /// <summary>A YAML error as a person reads it: where, then what (the innermost reason, which says the most)</summary>
    public static string Describe(YamlException e)
    {
        var reason = e.InnerException is { } inner && inner is not YamlException ? inner.Message : e.Message;
        while (e.InnerException is YamlException deeper)
        {
            e = deeper;
            reason = e.InnerException is { } innermost && innermost is not YamlException ? innermost.Message : e.Message;
        }
        return e.Start.Line > 0 ? $"Line {e.Start.Line}, column {e.Start.Column}: {reason}" : reason;
    }
}
