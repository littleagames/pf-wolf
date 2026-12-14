using PFWolf.Assets;
using PFWolf.Assets.Sounds;
using PFWolf.Definitions;
using PFWolf.Loaders;

namespace PFWolf.DocGen;

/// <summary>A definition file as the documentation shows it: where it goes, and its schema</summary>
/// <param name="Id">Its page's name (game-info)</param>
/// <param name="Title">The file as it's named (game-info.yaml, actordefs/*.yaml)</param>
/// <param name="Summary">What it holds, in a sentence</param>
/// <param name="ModPath">Where a mod keeps it; null when mods can't carry it</param>
/// <param name="BasePath">Where pfwolf.pk3 keeps it ({pack} is the game pack's id)</param>
/// <param name="Schema">Its fields</param>
/// <param name="Api">
/// Things that are called or typed (actions, script functions, commands, options), each with its
/// signature, shown as entries of their own rather than a table of fields
/// </param>
public sealed record DefinitionFile(string Id, string Title, string Summary, string? ModPath, string? BasePath, Func<FieldSchema> Schema,
    bool Api = false);

/// <summary>
/// The YAML files the game reads definitions from, and the types it reads them as (as
/// PfWolfPk3Loader.LoadEntry and the editor's YamlFileTypes read them)
/// </summary>
public static class DefinitionFiles
{
    public static IReadOnlyList<DefinitionFile> All { get; } =
    [
        new("modinfo", "modinfo.yaml", "About the mod: its name, version, author and the games it's made for.",
            "modinfo.yaml", null, () => Schema("modinfo")),
        new("gamepack-info", "gamepack-info.yaml", "The games (game packs) there are. A mod's adds games of its own; it can't change pfwolf.pk3's. How a game's files combine with those of the games it's built on is in the manual's How files combine.",
            "gamepack-info.yaml", "gamepacks/gamepack-info.yaml", () => Schema("gamepack-info")),
        new("game-info", "game-info.yaml", "The game's episodes, levels, skills, screens and game-wide settings. It can be split: each file in game-info/ (game-info/maps.yaml, say) is laid over game-info.yaml all the way down, in name order, as if it were part of it.",
            "game-info.yaml", "gamepacks/{pack}/game-info.yaml", () => Schema("game-info")),
        new("factions", "factions.yaml", "The sides actors are on, and how each treats the others.",
            "factions.yaml", "gamepacks/{pack}/factions.yaml", () => Schema("factions")),
        new("particles", "particles.yaml", "Particle effects, only for show: the kinds of particle (how each looks and moves) and the emitters that throw them out.",
            "particles.yaml", "gamepacks/{pack}/particles.yaml", () => Schema("particles")),
        new("actordefs", "actordefs/*.yaml", "Actor classes: the player, enemies, items, decorations and projectiles.",
            "actordefs/*.yaml", "actordefs/{pack}/*.yaml", () => Schema("actordefs")),
        new("actor-properties", "Actor properties", "The properties an actor class can set under properties:, and what each does.",
            "actordefs/*.yaml", "actordefs/{pack}/*.yaml", ActorProperties.Schema),
        new("actor-flags", "Actor flags", "The flags an actor class can have under flags:, and what each does.",
            "actordefs/*.yaml", "actordefs/{pack}/*.yaml", ActorFlags.Schema),
        new("actions", "Actions", "The thinks and actions actor states and map switches can run, and what each does.",
            "actordefs/*.yaml", "actordefs/{pack}/*.yaml", GameActions.Schema, Api: true),
        new("scripting", "Lua scripting", "What a mod's Lua scripts can use: the game table, actors' fields and methods, and Lua's own functions.",
            "scripts/*.lua", null, Scripting.ScriptApi.Schema, Api: true),
        new("console", "Console commands", "The commands the in-game console runs, and what each does.",
            null, null, ConsoleCommandsSchema.Build, Api: true),
        new("command-line", "Command-line options", "The options PFWolf starts with: the game, mods, a level to warp to, video, and more.",
            null, null, CommandLineSchema.Build, Api: true),
        new("mapdefs", "mapdefs/*.yaml", "What each value on a map's planes is: walls, doors, things, floors and more.",
            "mapdefs/*.yaml", "mapdefs/{pack}/*.yaml", () => Schema("mapdefs")),
        new("animdefs", "animdefs/*.yaml", "Animated textures and pictures. animdefs/*.yaml are every game's; animdefs/{pack}/*.yaml are that game's own, and replace a shared animation of the same name. A mod keeps its files directly in animdefs/, merged into the running game's.",
            "animdefs/*.yaml", "animdefs/{pack}/*.yaml", () => Schema("animdefs")),
        new("graphicdefs", "graphicdefs/*.yaml", "Pictures cut out of sprites, walls and other pictures.",
            "graphicdefs/*.yaml", "graphicdefs/{pack}/*.yaml", () => Schema("graphicdefs")),
        new("spritedefs", "spritedefs/*.yaml", "How sprites are drawn: a scale for sharper sprites (128x128 drawn the size of 64x64). spritedefs/*.yaml are every game's; spritedefs/{pack}/*.yaml are that game's own, whose scales win over the shared ones. A mod keeps its files directly in spritedefs/, merged scale by scale into the running game's.",
            "spritedefs/*.yaml", "spritedefs/{pack}/*.yaml", () => Schema("spritedefs")),
        new("colors", "colors.yaml", "Named colors for the menus, automap and other screens.",
            "colors.yaml", "gamepacks/{pack}/colors.yaml", () => Schema("colors")),
        new("fonts", "fonts.yaml", "The game's fonts, by name. A font not listed is looked up as a Wolf3D font of that name (a VGAGRAPH chunk or a file in fonts/).",
            "fonts.yaml", "gamepacks/{pack}/fonts.yaml", () => Schema("fonts")),
        new("hud-messages", "hud-messages.yaml", "How on-screen messages look.",
            "hud-messages.yaml", "gamepacks/{pack}/hud-messages.yaml", () => Schema("hud-messages")),
        new("translations", "translations.yaml", "Sprite color translations by name, each a list of ranges (ZDoom's) that recolor a sprite's palette indices as it's drawn. Every index starts as itself, and each range then recolors some, from the index's own color in the palette rather than what an earlier range made of it. "
            + "\"208:223=144:159\" puts those indices onto these, spread evenly (either way round); one index on its own (\"15=31\") is a range of one. "
            + "\"208:223=[255,0,0]:[64,0,0]\" puts them onto a gradient between two colors (0-255 each), the nearest palette color to each step; \"#FF0000:#400000\" works too. "
            + "\"1:254=%[0,0,0]:[2,0,0]\" desaturates: each index's own lightness picks the color between the two (each 0 to 2, 1 being full), keeping its shading. "
            + "A range ending \"below N\" only recolors from N rows below the sprite's top (its first row with anything drawn) down, for colors a sprite wears on its head and its body both. "
            + "Which translation an actor is drawn through is in the manual's Sprite colors.",
            "translations.yaml", "gamepacks/{pack}/translations.yaml", () => Schema("translations")),
        new("statusbar", "statusbar.yaml", "The status bar's layout. statusbar-fullscreen.yaml is laid out the same way, for the full-screen view.",
            "statusbar.yaml", "gamepacks/{pack}/statusbar.yaml", () => Schema("statusbar")),
        new("intermission", "intermission.yaml", "The screens between levels and at the end of an episode.",
            "intermission.yaml", "gamepacks/{pack}/intermission.yaml", () => Schema("intermission")),
        new("movies", "movies.yaml", "Movies the game plays.",
            "movies.yaml", "gamepacks/{pack}/movies.yaml", () => Schema("movies")),
        new("alias", "alias.yaml", "Other names for the game's assets.",
            "alias.yaml", "gamepacks/{pack}/alias.yaml", () => Schema("alias")),
        new("raw-data-map", "raw-data-map.yaml", "The names of the assets in the game's original data files.",
            "raw-data-map.yaml", "gamepacks/{pack}/raw-data-map.yaml", () => Schema("raw-data-map")),
        new("presenter", "presenter.yaml", "Blake Stone's text presenter: the fonts, shapes and sounds its scripts' ^ codes use, the message box over the status bar and the briefing window.",
            "presenter.yaml", "gamepacks/{pack}/presenter.yaml", () => Schema("presenter")),
        new("elevator", "elevator.yaml", "Blake Stone's floor-select panel (A_FloorSelect), or Planet Strike's teleporter map.",
            "elevator.yaml", "gamepacks/{pack}/elevator.yaml", () => Schema("elevator")),
        new("sound-seq", "sounds/sound-seq.yaml", "The game's sounds by name, and the files and data they come from.",
            "sounds/sound-seq.yaml", "sounds/sound-seq.yaml", () => Schema("sound-seq")),
        new("menudefs", "menudefs/*.yaml", "The menus. A mod's are merged over the game's by their items' and components' ids.",
            "menudefs/*.yaml", "menudefs/*.yaml", () => Schema("menudefs")),
        new("language", "language/*.yaml", "The game's text, by string id, one file per language (en-us.yaml).",
            "language/*.yaml", "gamepacks/{pack}/language/*.yaml", () => Schema("language")),
    ];

    // A YAML file's schema, from the table the game checks mods' keys by
    private static FieldSchema Schema(string id) => DefinitionFileSchemas.Get(id)!;
}
