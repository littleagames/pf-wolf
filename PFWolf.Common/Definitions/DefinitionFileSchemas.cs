using PFWolf.Assets;
using PFWolf.Assets.Sounds;
using PFWolf.Loaders;

namespace PFWolf.Definitions;

/// <summary>
/// What each YAML definition file is read as: its schema by the docs' page id (game-info,
/// mapdefs), and by the path a file has in pfwolf.pk3 (as PfWolfPk3Loader.LoadEntry reads it),
/// so the docs, the tests and the game's check of mods' keys go by one table
/// </summary>
public static class DefinitionFileSchemas
{
    /// <summary>
    /// The schema of a definition file by its id (the docs' page name), or null for an id that
    /// isn't a YAML file's. actordefs is the docs' hand-written ActorSchema; <see cref="ForLoadedPath"/>
    /// checks actor classes against ActorData itself, as the loader reads them.
    /// </summary>
    public static FieldSchema? Get(string id) => id switch
    {
        "modinfo" => FieldSchema.For(typeof(ModInfo)),
        "gamepack-info" => Entries("Games by id", typeof(GamePack)),
        "game-info" => FieldSchema.For(typeof(GameInfoAsset)),
        "factions" => FieldSchema.For(typeof(FactionsAsset)),
        "particles" => FieldSchema.For(typeof(ParticlesAsset)),
        "actordefs" => FieldSchema.Entries("", "Actor classes by name", ActorSchema.Build()),
        "mapdefs" => FieldSchema.For(typeof(MapObjectTranslationAsset)),
        "animdefs" => FieldSchema.Entries("", "Animations by name", AnimationSchema.Build()),
        "graphicdefs" => FieldSchema.Entries("", "Pictures by name", GraphicSchema.Build()),
        "spritedefs" => FieldSchema.For(typeof(SpriteDefinitionsAsset.Yaml)),
        "colors" => Entries("Colors by name: #RRGGBB or a palette index", typeof(string)),
        "fonts" => Entries("Fonts by name", typeof(FontDefinition)),
        "hud-messages" => Entries("Message styles by name", typeof(HudMessageStyleDefinition)),
        "translations" => Entries("Translations by name", typeof(List<string>)),
        "statusbar" => Entries("Status bar elements by name", typeof(StatusBarElement)),
        "intermission" => FieldSchema.For(typeof(IntermissionAsset)),
        "movies" => Entries("Movies by name", typeof(MovieInfo)),
        "alias" => FieldSchema.For(typeof(AliasAsset)),
        "raw-data-map" => FieldSchema.For(typeof(RawDataMapAsset)),
        "presenter" => FieldSchema.For(typeof(PresenterAsset)),
        "elevator" => FieldSchema.For(typeof(ElevatorAsset)),
        "sound-seq" => FieldSchema.For(typeof(SoundSequenceAsset)),
        "menudefs" => FieldSchema.For(typeof(MenuAsset)),
        "language" => Entries("Text by string id", typeof(string)),
        _ => null,
    };

    /// <summary>
    /// The schema a YAML file is read as, by its path as pfwolf.pk3 has it
    /// (gamepacks/wolf3d/game-info.yaml, actordefs/wolf3d/guards.yaml, menudefs/sound.yaml);
    /// null for a file that isn't checked
    /// </summary>
    public static FieldSchema? ForLoadedPath(string path)
    {
        var parts = path.Replace('\\', '/').Split('/');
        var name = Path.GetFileNameWithoutExtension(parts[^1]).ToLowerInvariant();
        return parts[0].ToLowerInvariant() switch
        {
            // ActorData itself, as the loader reads it: the docs' ActorSchema is written by hand
            "actordefs" => FieldSchema.For(typeof(Dictionary<string, ActorData>)),
            "mapdefs" or "animdefs" or "graphicdefs" or "spritedefs" or "menudefs" or "language" => Get(parts[0].ToLowerInvariant()),
            "sounds" when name.Contains("sound-seq") => Get("sound-seq"),
            "gamepacks" when parts.Length == 2 && name == "gamepack-info" => Get("gamepack-info"),
            "gamepacks" when parts.Length == 4 && parts[2].Equals("language", StringComparison.OrdinalIgnoreCase) => Get("language"),
            "gamepacks" when parts.Length == 4 && parts[2].Equals("game-info", StringComparison.OrdinalIgnoreCase) => Get("game-info"),
            "gamepacks" when parts.Length == 3 => Get(name == "statusbar-fullscreen" ? "statusbar" : name),
            _ => null,
        };
    }

    // A file that's a mapping of names to one kind of value
    private static FieldSchema Entries(string description, Type value) => FieldSchema.Entries("", description, FieldSchema.For(value));
}
