using PFWolf.Assets;
using PFWolf.Assets.Sounds;
using PFWolf.Definitions;
using PFWolf.Entities.Actors;
using PFWolf.Managers;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Loaders;

/// <summary>
/// Where one step of an asset came from: a source ("pfwolf.pk3", "mymod.pk3", "vswap.wl6"), the
/// file in it, and whether that step added the asset, replaced it, merged into it, or couldn't
/// be loaded and was left out
/// </summary>
public record AssetOrigin(string Source, string Path, string Action)
{
    public const string LeftOut = "left out";
}

public class PfWolfPk3Loader
{
    private Dictionary<string, Asset> _assets = [];
    private readonly string? _gamePackId;
    private readonly string _gameReleaseId;
    // The packs the running release is built on, nearest first, whose folders load first (the
    // farthest first of all) under the running pack's names
    private readonly List<string> _basePackIds = [];

    // Each asset's history, by key, for the assetinfo command
    private readonly Dictionary<string, List<AssetOrigin>> _origins = [];
    // The file being loaded, so AddAsset and MergeAsset can record it
    private AssetSourceEntry? _currentEntry;

    // Every YAML asset's document so far, by key, which the asset is read from and later files
    // merge into
    private readonly Dictionary<string, YamlMappingNode> _yamlTrees = [];
    // Assets whose documents base files have merged into since they were read, with how to read them
    private readonly Dictionary<string, Func<string, Asset>> _unreadTrees = [];

    // Files directly in maps/ other than .wad levels, in load order
    private readonly List<AssetSourceEntry> _mapDataFiles = [];

    // The file loading, by its path as pfwolf.pk3 has it (a mod's game-info.yaml is
    // gamepacks/{pack}/game-info.yaml): what its keys are checked against
    private string? _currentFullName;

    // The next script's place in load order (ScriptAsset.Order)
    private int _scriptOrder;

    /// <summary>
    /// Folders holding one subfolder per game pack (actordefs/wolf3d/, gamepacks/spear/,
    /// menudefs/blake/; the menus directly in menudefs/ are every pack's). In pfwolf.pk3, levels
    /// and sprites that belong to one game (Wolf3D's deathmatch arenas, its players' sprites) are
    /// in maps/wolf3d/ and sprites/wolf3d/, so a game that isn't built on it (a standalone one)
    /// doesn't get them. Demos too: demos/wolf3d/DEMO4.dmo is only Wolf3D's (a demo names its map by number).
    /// </summary>
    private static readonly string[] GamePackFolders = ["gamepacks/", "actordefs/", "mapdefs/", "animdefs/", "graphicdefs/", "spritedefs/", "menudefs/", "maps/", "sprites/", "scripts/", "demos/"];

    /// <summary>
    /// Picture folders whose subfolders are only for keeping files in order (sprites/guards/,
    /// textures/castle/): a file there is named by its file name, however deep. In sprites/, a
    /// subfolder named after a game pack is still that pack's (GamePackFolders).
    /// </summary>
    private static readonly string[] NestableFolders = ["textures/", "flats/", "sprites/"];

    // Every game pack gamepack-info lists, so sprites/{pack}/ can be told from any other subfolder
    private readonly HashSet<string> _packIds = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Files a mod keeps at its root that pfwolf.pk3 keeps in gamepacks/{pack}/
    /// </summary>
    private static readonly HashSet<string> ModRootGamePackFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "game-info.yaml", "colors.yaml", "fonts.yaml", "hud-messages.yaml", "statusbar.yaml", "statusbar-fullscreen.yaml", "intermission.yaml", "alias.yaml", "raw-data-map.yaml",
        "movies.yaml", "factions.yaml", "translations.yaml", "presenter.yaml", "elevator.yaml", "particles.yaml",
    };

    /// <summary>
    /// A game pack's own sounds, which a mod keeps only in gamepacks/{pack}/ (its sounds/sound-seq.yaml
    /// is laid over the shared sounds, which the pack's own win over)
    /// </summary>
    public const string PackSoundSeqFile = "sound-seq.yaml";

    /// <summary>
    /// The running release's palette, which PNG graphics and sprites are matched to.
    /// Only read when those references load in GetAssets, after gamepack-info is parsed.
    /// </summary>
    private string GamePalette => Load<GamePackInfoAsset>("gamepack-info").GetGamePalette(_gameReleaseId);

    /// <summary>
    /// Files that couldn't be loaded (mostly mods'): each was left out, or fell back to what it replaced
    /// </summary>
    public List<string> Warnings { get; } = [];

    /// <param name="sources">Where the base assets are read from, in load order (pfwolf.pk3). A later
    /// source's asset replaces, or merges into, an earlier one of the same name.</param>
    /// <param name="gamePackId">The running game pack; other packs' folders are skipped so their
    /// assets can't overwrite its own, apart from its base-pack's. Null loads every pack.</param>
    /// <param name="gameReleaseId">The running release's key in gamepacks/gamepack-info.yaml</param>
    /// <param name="modSources">Mods, in load order, laid over the base assets (see LoadModEntries)</param>
    public PfWolfPk3Loader(IReadOnlyList<IAssetSource> sources, string? gamePackId, string gameReleaseId,
        IReadOnlyList<IAssetSource>? modSources = null)
    {
        _gamePackId = gamePackId;
        _gameReleaseId = gameReleaseId;
        modSources ??= [];

        // Read first: the running release's base-pack decides which pack folders load, and in what order
        _currentEntry = sources
            .SelectMany(source => source.EntryPaths.Select(path => new AssetSourceEntry(source, path)))
            .FirstOrDefault(e => e.FullName.StartsWith("gamepacks/gamepack-info"));
        var gamePackInfo = _currentEntry == null ? null : ReadGamePackInfo(_currentEntry);
        if (gamePackInfo != null)
        {
            // The games mods add (a standalone game's own), so its base-pack chain is known. One
            // that can't be read was already warned about when the mod was opened.
            gamePackInfo = gamePackInfo.WithModGames(
                modSources.Select(source => (source.Name, Games: ModSource.ReadGames(source, [])))
                    .Where(mod => mod.Games != null)
                    .Select(mod => (mod.Name, mod.Games!)),
                Warn);

            AddAsset("gamepack-info", gamePackInfo);
            // The releases, and the packs they're built on: a pack's folder is named by its pack id
            // (gamepacks/blake/), which is its release's key too
            _packIds.UnionWith(gamePackInfo.GamePacks.Keys);
            _packIds.UnionWith(gamePackInfo.GamePacks.Values.Select(pack => pack.BasePack).OfType<string>().Where(id => id.Length > 0));
            _packIds.UnionWith(Enum.GetValues<GameType>().Select(GameTypes.GetGamePackId));
            if (!string.IsNullOrWhiteSpace(gamePackId))
                _packIds.Add(gamePackId);
            if (!string.IsNullOrWhiteSpace(gamePackId) && gamePackInfo.TryGetEntry(gameReleaseId, out _))
                _basePackIds = gamePackInfo.GetBasePackChain(gameReleaseId);
        }

        foreach (var (entry, fullName) in GetEntriesInLoadOrder(sources))
            LoadEntry(entry, fullName, isMod: false);
        ReadMergedTrees();

        LoadModEntries(modSources);
        _currentEntry = null;
    }

    private void LoadEntry(AssetSourceEntry entry, string fullName, bool isMod)
    {
        _currentEntry = entry;
        _currentFullName = fullName;
        var assetName = GetAssetReadyName(entry.Name);
        if (fullName.StartsWith("gamepacks/gamepack-info"))
            return;
        if (IsGameInfoPart(fullName))
        {
            // A part of the pack's game-info (its maps in game-info/maps.yaml, say), laid over its
            // game-info.yaml all the way down, as that is over its base pack's
            LoadYaml(entry, $"{fullName.Split('/')[1].ToLowerInvariant()}/game-info", isMod, mergeLevels: AllLevels,
                YamlDataEntryLoader.Deserialize<GameInfoAsset>, expand: GameInfoFormerKeys.Rename);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && fullName.Contains("alias"))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 0, YamlDataEntryLoader.Deserialize<AliasAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && fullName.Contains("game-info"))
        {
            // A pack's game-info is laid over its base pack's all the way down, so it gives only
            // what it changes (and tags what it doesn't have !remove)
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: AllLevels, YamlDataEntryLoader.Deserialize<GameInfoAsset>,
                expand: GameInfoFormerKeys.Rename);   // keys as written up to 0.9.5 read in their groups, before any merge
            return;
        }
        if (fullName.StartsWith("gamepacks/") && fullName.Contains("raw-data-map"))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1, YamlDataEntryLoader.Deserialize<RawDataMapAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("colors.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            try
            {
                LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                    yaml => new ColorThemeAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, string>>(yaml)));
            }
            catch (Exception ex)
            {
                WarningLog.Write($"Error loading colors from '{fullName}': {ex.Message}");
                throw;
            }
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("fonts.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new FontDefinitionsAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, FontDefinition>>(yaml)));
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("hud-messages.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new HudMessageStylesAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, HudMessageStyleDefinition>>(yaml)));
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("factions.yaml", StringComparison.OrdinalIgnoreCase))
        {
            // A pack's factions are laid over its base pack's all the way down, as game-info is
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: AllLevels, YamlDataEntryLoader.Deserialize<FactionsAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("particles.yaml", StringComparison.OrdinalIgnoreCase))
        {
            // A pack's particles are laid over its base pack's all the way down, as factions are
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: AllLevels, YamlDataEntryLoader.Deserialize<ParticlesAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("translations.yaml", StringComparison.OrdinalIgnoreCase))
        {
            // A pack's translation replaces its base pack's of the same name whole
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new TranslationsAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, List<string>>>(yaml)));
            return;
        }
        // statusbar-fullscreen.yaml: the layout drawn over the view while it's full screen (view size 21)
        if (fullName.StartsWith("gamepacks/") && (entry.Name.Equals("statusbar.yaml", StringComparison.OrdinalIgnoreCase)
            || entry.Name.Equals("statusbar-fullscreen.yaml", StringComparison.OrdinalIgnoreCase)))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new StatusBarAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, StatusBarElement>>(yaml)));
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("sound-seq.yaml", StringComparison.OrdinalIgnoreCase))
        {
            // A pack's own sounds, whose entries win over the shared sounds/sound-seq.yaml's
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 2, YamlDataEntryLoader.Deserialize<SoundSequenceAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("intermission.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 2, YamlDataEntryLoader.Deserialize<IntermissionAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("presenter.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 2, YamlDataEntryLoader.Deserialize<PresenterAsset>);
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("movies.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new MoviesAsset { Movies = YamlDataEntryLoader.Deserialize<Dictionary<string, MovieInfo>>(yaml) });
            return;
        }
        if (fullName.StartsWith("gamepacks/") && entry.Name.Equals("elevator.yaml", StringComparison.OrdinalIgnoreCase))
        {
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 2, YamlDataEntryLoader.Deserialize<ElevatorAsset>);
            return;
        }
        if (fullName.StartsWith("language/")
            || (fullName.StartsWith("gamepacks/") && fullName.Contains("/language/")))
        {
            // language/en-us -> "language/en-us", gamepacks/wolf3d/language/en-us -> "wolf3d/language/en-us"
            var uniqueName = GetAssetReadyName(fullName, ignoreFirstDirectory: fullName.StartsWith("gamepacks/"));
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new LanguageAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, string>>(yaml)));
            return;
        }

        if (fullName.StartsWith("actordefs/"))
        {
            // actordefs/{pack}/*.yaml -> "{pack}/actordefs"; files directly in actordefs/
            // (native.yaml, deathcam.yaml) -> "actordefs", shared by every pack
            var uniqueName = GetPackUniqueAssetName(fullName);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new ActorTranslationAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, ActorData>>(yaml)),
                ActorTranslationAsset.MergeYaml);
            return;
        }

        if (fullName.StartsWith("menudefs/"))
        {
            // menudefs/main-menu.yaml -> "main-menu"; a pack's own, menudefs/blake/main-menu.yaml,
            // -> "blake/main-menu", which that pack uses in its place (AssetManager.GetMenu). A
            // mod's menudefs/options.yaml merges over the menu the running pack uses: its own if
            // it has one, else the shared one (MenuAsset.MergeYaml)
            var menuName = GetAssetReadyName(fullName, ignoreFirstDirectory: true);
            if (isMod && _yamlTrees.ContainsKey(GetKey($"{_gamePackId}/{menuName}", nameof(MenuAsset))))
                menuName = $"{_gamePackId}/{menuName}";
            LoadYaml(entry, menuName, isMod, mergeLevels: 0, YamlDataEntryLoader.Deserialize<MenuAsset>, MenuAsset.MergeYaml);
            return;
        }

        if (fullName.StartsWith("mapdefs/"))
        {
            // TODO: Get the folder after mapdefs to determine the mapdef type (Wolf3d, spear), if there's a second folder, then its map01, map02
            // If there is no folders, then it is the base/default
            var uniqueName = GetPackUniqueAssetName(fullName);
            // Short forms (walls, id ranges) are written out first, so a mod's entry merges over each
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 2, YamlDataEntryLoader.Deserialize<MapObjectTranslationAsset>,
                expand: MapDefsShorthand.Expand);
            return;
        }

        if (fullName.StartsWith("animdefs/"))
        {
            // animdefs/*.yaml -> "animdefs", every pack's; animdefs/{pack}/*.yaml -> "{pack}/animdefs",
            // whose animations replace the shared ones of the same name (AssetManager.BuildAnimations)
            var uniqueName = GetPackUniqueAssetName(fullName);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new AnimationDefinitionsAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, AnimationDefinition>>(yaml)));
            return;
        }

        if (fullName.StartsWith("graphicdefs/"))
        {
            // graphicdefs/*.yaml -> "graphicdefs", every pack's; graphicdefs/{pack}/*.yaml ->
            // "{pack}/graphicdefs", whose pictures replace the shared ones of the same name
            // (AssetManager.BuildCroppedGraphics)
            var uniqueName = GetPackUniqueAssetName(fullName);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 1,
                yaml => new GraphicDefinitionsAsset(YamlDataEntryLoader.Deserialize<Dictionary<string, GraphicDefinition>>(yaml)));
            return;
        }

        if (fullName.StartsWith("spritedefs/"))
        {
            // spritedefs/*.yaml -> "spritedefs", every pack's; spritedefs/{pack}/*.yaml ->
            // "{pack}/spritedefs", whose entries win over the shared ones of the same name
            // (AssetManager.BuildSpriteScales). Merged entry by entry within scales:
            var uniqueName = GetPackUniqueAssetName(fullName);
            LoadYaml(entry, uniqueName, isMod, mergeLevels: 2,
                yaml => SpriteDefinitionsAsset.From(YamlDataEntryLoader.Deserialize<SpriteDefinitionsAsset.Yaml>(yaml)));
            return;
        }

        if (fullName.StartsWith("graphics/"))
        {
            // 1) Validate file is a valid graphic to load
            // 2) Load asset reference to pack, and what type it is
            // TODO: distinguish between PNG and other formats by using a "try load" for each data type of a graphic
            // Then I can use this same loader for wolf3d file formats as well
            try
            {
                AddReference(assetName, () => GraphicDataLoader.Load(entry.Open(), sourcePalette: Load<Palette>(GamePalette)));
            }
            catch (Exception e)
            {
                WarningLog.Write($"Error loading asset '{assetName}': {e.Message}");
            }
            return;
        }

        if (fullName.StartsWith("fonts/"))
        {
            // Wolf3D-format font files, used by name like SmallFont and LargeFont (a file of
            // the same name replaces one of those)
            try
            {
                using var stream = entry.Open();
                AddAsset(assetName, FontAsset.FromFile(stream.ToArray()));
            }
            catch (Exception e)
            {
                WarningLog.Write($"Error loading font '{fullName}': {e.Message}");
            }
            return;
        }

        if (IsIn(fullName, "textures/") || IsIn(fullName, "flats/"))
        {
            // wall textures of any size (a VSWAP wall of the same name is replaced); flats/ is
            // ECWolf's folder for floor and ceiling textures, which are textures like any other.
            // Named by file name, in whatever subfolders (NestableFolders).
            AddReference(assetName, () => TextureAsset.FromGraphic(
                GraphicDataLoader.Load(entry.Open(), sourcePalette: Load<Palette>(GamePalette))));
            return;
        }

        if (fullName.StartsWith("palettes/"))
        {
            AddReference(assetName, () => PaletteDataLoader.Load(entry.Open()));
            return;
        }

        if (fullName.StartsWith("sounds/") && fullName.Contains("sound-seq"))
        {
            LoadYaml(entry, assetName, isMod, mergeLevels: 0, YamlDataEntryLoader.Deserialize<SoundSequenceAsset>);
            return;
        }

        if (fullName.StartsWith("sounds/"))
        {
            // sounds/NAME.wav (or .ogg, .mp3) is the digitized sound NAME, in place of the game's
            // own of that name, or a new one for sound-seq to name. sounds/NAME.pcs and .adl, PC
            // speaker and AdLib sounds as AUDIOT keeps them, do the same for those: told by their
            // names, since they have no signature
            if (entry.Name.EndsWith(".pcs", StringComparison.OrdinalIgnoreCase))
                AddReference(assetName, () => PcSound.FromFile(entry.Open().ToArray()));
            else if (entry.Name.EndsWith(".adl", StringComparison.OrdinalIgnoreCase))
                AddReference(assetName, () => AdLibSound.FromFile(entry.Open().ToArray()));
            else
                AddReference(assetName, () => new SoundFileAsset(entry.Open().ToArray()));
            return;
        }

        if (fullName.StartsWith("music/"))
        {
            // music/NAME.ogg (or .mp3, .wav) plays in place of the IMF song NAME, or as a new song.
            // music/NAME.imf (or .wlf), a Wolf3D IMF song, replaces the song NAME too: told by its
            // name, since an IMF has no signature
            if (entry.Name.EndsWith(".imf", StringComparison.OrdinalIgnoreCase)
                || entry.Name.EndsWith(".wlf", StringComparison.OrdinalIgnoreCase))
            {
                // A music file of the name, from a pack beneath, would be played over it
                _assets.Remove(GetKey(assetName, nameof(MusicFileAsset)));
                AddReference(assetName, () => Wolf3dImfAudio.FromFile(entry.Open().ToArray()));
            }
            else
                AddReference(assetName, () => new MusicFileAsset(entry.Open().ToArray()));
            return;
        }

        if (fullName.StartsWith("texts/"))
        {
            // texts/NAME.txt is the text NAME (HELPART, ENDART1, a Blake briefing): in place of the
            // data files' own of that name, or a new one for game-info to show
            AddAsset(assetName, TextAsset.FromFile(entry.Open().ToArray()));
            return;
        }

        if (fullName.StartsWith("demos/"))
        {
            // demos/NAME.dmo, a demo in id's format: DEMO0-9 in place of the data files' own of
            // that number, or new ones the title loop plays too; any other name for playdemo
            if (entry.Name.EndsWith(".dmo", StringComparison.OrdinalIgnoreCase))
                AddAsset(assetName, new DemoAsset(entry.Open().ToArray()));
            return;
        }

        if (IsIn(fullName, "sprites/"))
        {
            // Named by file name, in whatever subfolders (NestableFolders)
            if (!SpriteFileName.TrySplit(assetName, out var drawn, out var mirrored))
            {
                AddReference(assetName, () => PngSpriteDataLoader.Load(entry.Open(), sourcePalette: Load<Palette>(GamePalette)));
                return;
            }

            // GARDA2A8 is GARDA2, and GARDA8 mirrored: read once for the two
            SpriteAsset? read = null;
            SpriteAsset Read() => read ??= PngSpriteDataLoader.Load(entry.Open(), sourcePalette: Load<Palette>(GamePalette));
            if (!HasOwnSprite(drawn))
                AddReference(drawn, Read);
            if (!HasOwnSprite(mirrored))
                AddReference(mirrored, () => Read().Mirror());
            return;
        }

        if (fullName.StartsWith("scripts/"))
        {
            // scripts/NAME.lua, a Lua script, in whatever subfolders: they all run, in load
            // order; a later file of the same name in place of the earlier
            if (entry.Name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
                AddAsset(assetName, ScriptAsset.FromFile(entry.Open().ToArray(), $"{entry.Source.Name}: {entry.FullName}", _scriptOrder++));
            return;
        }

        if (fullName.StartsWith("maps/"))
        {
            // maps/NAME.wad, an ECWolf binary map, is the level NAME: in place of the game's own
            // level of that name, or a new one for game-info to send the player to
            if (entry.Name.EndsWith(".wad", StringComparison.OrdinalIgnoreCase))
                AddReference(assetName, () => EcWolfMapLoader.Load(entry.Open().ToArray()));
            // maps/NAME.uwmf: a UWMF level as a plain text file (a TEXTMAP outside a WAD)
            else if (entry.Name.EndsWith(".uwmf", StringComparison.OrdinalIgnoreCase))
                AddReference(assetName, () => EcWolfMapLoader.LoadUwmf(entry.Open().ToArray()));
            else if (fullName.IndexOf('/', "maps/".Length) < 0)
                _mapDataFiles.Add(entry);       // maybe half of a GAMEMAPS/MAPHEAD pair (FindMapFilePair)
            return;
        }
    }

    /// <summary>
    /// Reads a YAML file into an asset. Every YAML asset is kept as a document (see YamlTree), and
    /// read from it. From the base pk3, with <paramref name="mergeLevels"/> a file merges into
    /// the document loaded under that name before it that many levels down (see
    /// YamlTree.MergeLevels; <paramref name="merge"/> in its place for one with its own rule);
    /// with 0 it replaces it. A mod's file is laid over the document loaded under that name so
    /// far all the way down (see YamlTree.DeepMerge), and what that reads as replaces the asset,
    /// so a mod only has to give what it changes. Either can tag keys !remove to take them out.
    /// </summary>
    // mergeLevels for files that merge all the way down, as a mod's do
    private const int AllLevels = int.MaxValue;

    /// <param name="expand">Writes out a file's short forms in its document before it's merged (and says whether it did)</param>
    private void LoadYaml(AssetSourceEntry entry, string assetName, bool isMod, int mergeLevels, Func<string, Asset> read,
        Action<YamlMappingNode, YamlMappingNode, bool>? merge = null, Func<YamlMappingNode, bool>? expand = null)
    {
        var yaml = YamlDataEntryLoader.ReadText(entry.Open());
        var tree = YamlTree.Parse(yaml) ?? (YamlTree.IsEmptyDocument(yaml) ? new YamlMappingNode() : null);
        if (tree != null && expand != null && expand(tree))
            yaml = YamlTree.ToText(tree);
        if (isMod && tree != null)
            WarnOfUnreadKeys(entry, tree);

        // !remove keys only mean something against the document they're laid over, so the file
        // is read (checked) without them
        var asset = tree != null && YamlTree.HasMergeTags(tree)
            ? read(YamlTree.ToText(YamlTree.WithoutMergeTags(tree)))
            : read(yaml);
        var key = GetKey(assetName, GetAssetTypeName(asset));

        if (tree == null)
        {
            // Not a mapping, so there's nothing to merge: it replaces the asset
            _yamlTrees.Remove(key);
            _unreadTrees.Remove(key);
            AddAsset(assetName, asset);
            return;
        }

        if (!isMod)
        {
            if (mergeLevels > 0 && _yamlTrees.TryGetValue(key, out var existingTree))
            {
                if (merge != null)
                    merge(existingTree, tree, false);
                else
                    YamlTree.MergeLevels(existingTree, tree, mergeLevels);
                RecordOrigin(key, "merged");
                _unreadTrees[key] = read;   // read once every base file is in (ReadMergedTrees)
                return;
            }

            _yamlTrees[key] = YamlTree.WithoutMergeTags(tree);
            _unreadTrees.Remove(key);
            AddAsset(assetName, asset);
            return;
        }

        if (_yamlTrees.TryGetValue(key, out var baseTree))
        {
            // Merged into a copy, so a file that doesn't read as the asset leaves the tree as it was
            var merged = YamlTree.Clone(baseTree);
            if (merge != null)
                merge(merged, tree, true);
            else
                YamlTree.DeepMerge(merged, tree);
            asset = read(YamlTree.ToText(merged));
            _yamlTrees[key] = merged;
            AddAsset(assetName, asset, action: "merged");
            return;
        }

        _yamlTrees[key] = YamlTree.WithoutMergeTags(tree);
        AddAsset(assetName, asset);
    }

    /// <summary>
    /// Reads each asset that base files merged into from its document, as it stands once all of
    /// pfwolf.pk3's files are in
    /// </summary>
    private void ReadMergedTrees()
    {
        foreach (var (key, read) in _unreadTrees)
            _assets[key] = read(YamlTree.ToText(_yamlTrees[key]));
        _unreadTrees.Clear();
    }

    /// <summary>
    /// Loads the mods' files after everything in pfwolf.pk3. Mods keep everything at their root
    /// and apply to whichever game pack is running, so their data files load as if they were in
    /// the running pack's folders (see GetModEntryPath). A mod for several games can also keep
    /// one game's files in that pack's folder (gamepacks/wolf3d/game-info.yaml, maps/wolf3d/,
    /// sprites/wolf3d/): those load only for that pack and the packs built on it, after the
    /// mod's root files, the farthest base pack's first. A file that can't be read is left out.
    /// </summary>
    private void LoadModEntries(IReadOnlyList<IAssetSource> modSources)
    {
        if (modSources.Count > 0 && string.IsNullOrWhiteSpace(_gamePackId))
        {
            Warn("Mods need a game pack to load into; none are loaded");
            return;
        }

        foreach (var source in modSources)
        {
            var skippedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var entries = new List<(AssetSourceEntry Entry, string FullName)>();
            var packEntries = Enumerable.Range(0, _basePackIds.Count + 1).Select(_ => new List<(AssetSourceEntry, string)>()).ToList();
            foreach (var path in source.EntryPaths)
            {
                var entry = new AssetSourceEntry(source, path);
                var packFolder = GetModPackFolder(path);
                if (packFolder == null)
                {
                    var fullName = GetModEntryPath(entry, skippedFolders);
                    if (fullName != null)
                        entries.Add((entry, fullName));
                    continue;
                }

                // Another game's folder: not for this one
                var (folder, pack, packPath) = packFolder.Value;
                var depth = pack.Equals(_gamePackId, StringComparison.OrdinalIgnoreCase)
                    ? _basePackIds.Count
                    : _basePackIds.FindIndex(id => id.Equals(pack, StringComparison.OrdinalIgnoreCase)) is var i and >= 0 ? _basePackIds.Count - 1 - i : -1;
                if (depth < 0)
                    continue;

                var packEntryName = folder == "gamepacks/" ? GetModPackFileName(source, pack, packPath, skippedFolders) : path;
                if (packEntryName != null)
                    packEntries[depth].Add((entry, packEntryName));
            }

            foreach (var (entry, fullName) in PartsLast(entries).Concat(packEntries.SelectMany(PartsLast)))
            {
                try
                {
                    LoadEntry(entry, fullName, isMod: true);
                }
                catch (Exception e)
                {
                    Warn($"{source.Name}: {entry.FullName} can't be loaded, so it's left out: {e.Message}");
                }
            }
        }
    }

    /// <summary>
    /// For a mod's file in one game's folder (gamepacks/wolf3d/game-info.yaml, maps/wolf3d/DM01.wad,
    /// sprites/wolf3d/X.png), that folder, the pack, and the path inside the pack's folder. Null
    /// for any other file, including a subfolder of maps/ or sprites/ not named after a game pack.
    /// </summary>
    private (string Folder, string Pack, string Path)? GetModPackFolder(string path)
    {
        foreach (var folder in (string[])["gamepacks/", "maps/", "sprites/", "demos/"])
        {
            if (!path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                continue;

            var packFolderEnd = path.IndexOf('/', folder.Length);
            if (packFolderEnd < 0)
                return null;

            var pack = path.Substring(folder.Length, packFolderEnd - folder.Length);
            if (!_packIds.Contains(pack))
                return null;
            return (folder, pack, path.Substring(packFolderEnd + 1));
        }

        return null;
    }

    /// <summary>
    /// Where a mod's gamepacks/{pack}/ file loads: the files a mod could keep at its root
    /// (game-info.yaml, colors.yaml, ...) and language/*.yaml, as in the running pack's folder.
    /// Anything else there is warned about once and left out.
    /// </summary>
    private string? GetModPackFileName(IAssetSource source, string pack, string rest, HashSet<string> skippedFolders)
    {
        if (ModRootGamePackFiles.Contains(rest))
            return $"gamepacks/{_gamePackId}/{rest.ToLowerInvariant()}";
        if (rest.StartsWith("language/", StringComparison.OrdinalIgnoreCase) && rest.IndexOf('/', "language/".Length) < 0)
            return $"gamepacks/{_gamePackId}/language/{rest.Substring("language/".Length)}";
        if (IsGameInfoPart($"gamepacks/{pack}/{rest}"))
            return $"gamepacks/{_gamePackId}/game-info/{rest.Substring("game-info/".Length).ToLowerInvariant()}";
        // A pack's own sounds (Blake Stone's doors/open) win over every sounds/sound-seq.yaml: a
        // mod changes those in the pack's folder, laid over the pack's own sound-seq.yaml
        if (rest.Equals(PackSoundSeqFile, StringComparison.OrdinalIgnoreCase))
            return $"gamepacks/{_gamePackId}/{PackSoundSeqFile}";

        WarnOnce(source, skippedFolders, $"gamepacks/{pack}/{rest}",
            $"a mod's gamepacks/{pack}/ holds only {string.Join(", ", ModRootGamePackFiles)}, {PackSoundSeqFile}, game-info/ and language/");
        return null;
    }

    /// <summary>
    /// Where a mod's file loads as if it were in pfwolf.pk3 (actordefs/x.yaml ->
    /// actordefs/{pack}/x.yaml, language/en-us.yaml -> gamepacks/{pack}/language/en-us.yaml,
    /// game-info.yaml -> gamepacks/{pack}/game-info.yaml), or null to leave it out
    /// </summary>
    private string? GetModEntryPath(AssetSourceEntry entry, HashSet<string> skippedFolders)
    {
        var path = entry.FullName;
        var slash = path.IndexOf('/');
        if (slash < 0)
            // (gamepack-info.yaml, the games a mod adds, was read before anything loaded)
            return ModRootGamePackFiles.Contains(path) ? $"gamepacks/{_gamePackId}/{path.ToLowerInvariant()}" : null;

        var folder = path.Substring(0, slash + 1).ToLowerInvariant();
        var rest = path.Substring(slash + 1);
        switch (folder)
        {
            case "actordefs/":
            case "mapdefs/":
            case "animdefs/":
            case "graphicdefs/":
            case "spritedefs/":
            case "language/":
                if (rest.Contains('/'))
                {
                    WarnOnce(entry.Source, skippedFolders, path.Substring(0, path.LastIndexOf('/') + 1),
                        "mods keep these files directly in actordefs/, mapdefs/, animdefs/, graphicdefs/, spritedefs/ and language/, without subfolders");
                    return null;
                }
                return folder == "language/"
                    ? $"gamepacks/{_gamePackId}/language/{rest}"
                    : $"{folder}{_gamePackId}/{rest}";

            case "game-info/":
                // Parts of the mod's game-info, laid over its game-info.yaml (if it has one)
                if (rest.Contains('/') || !rest.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase))
                {
                    WarnOnce(entry.Source, skippedFolders, rest.Contains('/') ? path.Substring(0, path.LastIndexOf('/') + 1) : path,
                        "a mod's game-info/ holds .yaml files, parts of its game-info, without subfolders");
                    return null;
                }
                return $"gamepacks/{_gamePackId}/game-info/{rest.ToLowerInvariant()}";

            case "menudefs/":
                // A menu of the same name is merged over (MenuAsset.MergeYaml); a new name adds a menu
                if (rest.Contains('/'))
                {
                    WarnOnce(entry.Source, skippedFolders, path.Substring(0, path.LastIndexOf('/') + 1),
                        "mods keep their menus directly in menudefs/, without subfolders");
                    return null;
                }
                return folder + rest;

            case "gamepacks/":
                // (gamepacks/{a known pack}/ was taken by GetModPackFolder)
                WarnOnce(entry.Source, skippedFolders, folder,
                    "mods keep game-info.yaml, colors.yaml and the rest at their root, for whichever game is running, "
                    + "or in gamepacks/{pack}/ for one game");
                return null;

            default:
                // graphics/, sprites/, fonts/, palettes/, sounds/, texts/: named by file name, as in pfwolf.pk3
                return folder + rest;
        }
    }

    private void WarnOnce(IAssetSource source, HashSet<string> warnedFolders, string folder, string reason)
    {
        if (warnedFolders.Add(folder))
            Warn($"{source.Name}: {folder} is left out: {reason}");
    }

    // How many of one file's unread keys the warnings list (the signon screen); the rest go to the log only
    private const int UnreadKeysShown = 3;

    /// <summary>
    /// Warns of the keys in a mod's file that the game doesn't read (a misspelt death-cam does
    /// nothing, as the loader skips what it doesn't know): each in the log, the first few on the
    /// signon screen. pfwolf.pk3's own are checked by the tests (YamlKeyTests).
    /// </summary>
    private void WarnOfUnreadKeys(AssetSourceEntry entry, YamlMappingNode tree)
    {
        if (_currentFullName == null || DefinitionFileSchemas.ForLoadedPath(_currentFullName) is not { } schema)
            return;

        var problems = new List<string>();
        try
        {
            YamlKeyCheck.Check(tree, schema, $"{entry.Source.Name}: {entry.FullName}", problems);
        }
        catch (Exception e)
        {
            // Only a check: the file loads (or doesn't) as it would without it
            WarningLog.Write($"{entry.Source.Name}: {entry.FullName}: its keys couldn't be checked: {e.Message}");
            return;
        }

        foreach (var problem in problems.Take(UnreadKeysShown))
            Warn(problem);
        foreach (var problem in problems.Skip(UnreadKeysShown))
            WarningLog.Write(problem);
        if (problems.Count > UnreadKeysShown)
            Warnings.Add($"{entry.Source.Name}: {entry.FullName}: {problems.Count - UnreadKeysShown} more keys the game doesn't read (listed in the log)");
    }

    private void Warn(string message)
    {
        WarningLog.Write(message);
        Warnings.Add(message);
    }

    /// <summary>
    /// The packs gamepack-info builds a release on (its base-pack and theirs, nearest first), read
    /// ahead of loading, so that mods can be picked by them before they're loaded
    /// </summary>
    public static IReadOnlyList<string> ReadBasePackIds(IAssetSource source, string gameReleaseId)
        => ReadGamePackInfo(source)?.GetBasePackChain(gameReleaseId) ?? [];

    /// <summary>
    /// A source's gamepacks/gamepack-info.yaml, read on its own ahead of loading (to pick the game
    /// by the data files there are, and mods by base-pack), or null when it has none
    /// </summary>
    public static GamePackInfoAsset? ReadGamePackInfo(IAssetSource source)
    {
        var path = source.EntryPaths.FirstOrDefault(p => p.StartsWith("gamepacks/gamepack-info"));
        return path == null ? null : ReadGamePackInfo(new AssetSourceEntry(source, path));
    }

    // TODO: Identify this one as a unique, there should only be one of these
    private static GamePackInfoAsset ReadGamePackInfo(AssetSourceEntry entry)
    {
        try
        {
            var data = YamlDataEntryLoader.Read<Dictionary<string, GamePack>>(entry.Open());
            return new GamePackInfoAsset(data);
        }
        catch (Exception ex)
        {
            WarningLog.Write($"Error parsing YAML from '{entry.FullName}': {ex.GetType().Name}");
            WarningLog.Write($"Message: {ex.Message}");
            if (ex.InnerException != null)
                WarningLog.Write($"Inner exception: {ex.InnerException.Message}");
            throw;
        }
    }

    /// <summary>
    /// The entries to load, each with the path to load it under. Without a running pack that's
    /// every entry as-is. With one, other packs' folders are left out, except those of the packs
    /// it's built on: those come first, the farthest pack first (wolf3d, then spear, for
    /// spear-demo), and are renamed into the running pack's folder (actordefs/wolf3d/guards.yaml
    /// -> actordefs/spear/guards.yaml), so each nearer pack's files, and the running pack's own
    /// last of all, override or merge into them under the same asset names. Within each pack's
    /// group, sources keep their order.
    /// </summary>
    private IEnumerable<(AssetSourceEntry Entry, string FullName)> GetEntriesInLoadOrder(IReadOnlyList<IAssetSource> sources)
    {
        var basePackEntries = _basePackIds.Select(_ => new List<(AssetSourceEntry, string)>()).ToList();
        var entries = new List<(AssetSourceEntry, string)>();

        foreach (var entry in sources.SelectMany(source => source.EntryPaths.Select(path => new AssetSourceEntry(source, path))))
        {
            var packFolder = GetGamePackFolder(entry.FullName);
            if (string.IsNullOrWhiteSpace(_gamePackId) || packFolder == null
                || packFolder.Value.Pack.Equals(_gamePackId, StringComparison.OrdinalIgnoreCase))
            {
                entries.Add((entry, entry.FullName));
                continue;
            }

            var (folder, pack) = packFolder.Value;
            var depth = _basePackIds.FindIndex(id => id.Equals(pack, StringComparison.OrdinalIgnoreCase));
            if (depth >= 0)
                basePackEntries[depth].Add((entry, folder + _gamePackId + entry.FullName.Substring(folder.Length + pack.Length)));
        }

        return basePackEntries.AsEnumerable().Reverse().SelectMany(PartsLast).Concat(PartsLast(entries));
    }

    /// <summary>gamepacks/{pack}/game-info/NAME.yaml: a part of the pack's game-info (as the loader names it)</summary>
    public static bool IsGameInfoPart(string fullName)
    {
        var parts = fullName.Replace('\\', '/').Split('/');
        return parts.Length == 4 && parts[0].Equals("gamepacks", StringComparison.OrdinalIgnoreCase)
            && parts[2].Equals("game-info", StringComparison.OrdinalIgnoreCase)
            && parts[3].EndsWith(".yaml", StringComparison.OrdinalIgnoreCase);
    }

    // A pack's files in their order, but its game-info parts after its game-info.yaml (whatever
    // order the pk3 or folder lists them in), each part in name order
    private static IEnumerable<(AssetSourceEntry Entry, string FullName)> PartsLast(IEnumerable<(AssetSourceEntry Entry, string FullName)> entries)
        => entries.Where(e => !IsGameInfoPart(e.FullName))
            .Concat(entries.Where(e => IsGameInfoPart(e.FullName)).OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// For an entry inside a per-pack folder's pack subfolder (actordefs/wolf3d/guards.yaml),
    /// that folder ("actordefs/") and pack ("wolf3d"). Null otherwise, including files directly
    /// in those folders (gamepacks/gamepack-info.yaml), which belong to every pack, and those in
    /// a picture folder's subfolder that isn't named after a pack (sprites/guards/GARDA1.png).
    /// </summary>
    private (string Folder, string Pack)? GetGamePackFolder(string fullName)
    {
        foreach (var folder in GamePackFolders)
        {
            if (!fullName.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                continue;

            var packFolderEnd = fullName.IndexOf('/', folder.Length);
            if (packFolderEnd < 0)
                return null;

            var pack = fullName.Substring(folder.Length, packFolderEnd - folder.Length);
            if (IsNestable(folder) && !_packIds.Contains(pack))
                return null;
            return (folder, pack);
        }

        return null;
    }

    private static bool IsNestable(string folder)
        => NestableFolders.Contains(folder, StringComparer.OrdinalIgnoreCase);

    // Whether a file is somewhere in a picture folder (textures/castle/WALL1.png counts as textures/)
    private static bool IsIn(string fullName, string folder)
        => fullName.StartsWith(folder, StringComparison.OrdinalIgnoreCase);

    // Whether the source being loaded has given this sprite a file of its own already (GARDA8.png),
    // for the same games: that wins over one beside it for two views (GARDA2A8.png), whichever
    // order they come in
    private bool HasOwnSprite(string assetName)
    {
        if (_currentEntry == null || !_origins.TryGetValue(GetKey(assetName, nameof(SpriteAsset)), out var origins))
            return false;
        var last = origins[^1];
        return last.Source == _currentEntry.Source.Name
            && GetModPackFolder(last.Path)?.Pack == GetModPackFolder(_currentEntry.FullName)?.Pack
            && !SpriteFileName.TrySplit(Path.GetFileNameWithoutExtension(last.Path), out _, out _);
    }

    private void AddReference<T>(string assetName, Func<T> assetLoader) where T : Asset
    {
        // A file that won't load falls back to the one it replaced, so a mod's broken picture
        // doesn't leave the game without one
        Func<T>? fallback = _assets.GetValueOrDefault(GetKey(assetName, typeof(T).Name)) switch
        {
            AssetReference<T> reference => reference.Load,
            T loaded => () => loaded,
            _ => null,
        };
        if (fallback != null)
        {
            var load = assetLoader;
            var where = _currentEntry == null ? assetName : $"{_currentEntry.Source.Name}: {_currentEntry.FullName}";
            assetLoader = () =>
            {
                try
                {
                    return load();
                }
                catch (Exception e)
                {
                    Warn($"{where} can't be loaded, so the one it replaces is used: {e.Message}");
                    return fallback();
                }
            };
        }

        AddAsset(assetName, new AssetReference<T>(assetLoader));
    }

    private void AddAsset(string assetName, Asset asset, bool overwrite = true, string? action = null)
    {
        var key = GetKey(assetName, GetAssetTypeName(asset));

        if (!_assets.TryAdd(key, asset))
        {
            if (!overwrite)
                return;
            _assets[key] = asset;
            RecordOrigin(key, action ?? "replaced");
            return;
        }

        RecordOrigin(key, action ?? "added");
    }

    private void RecordOrigin(string key, string action)
    {
        if (_currentEntry == null)
            return;

        var origin = new AssetOrigin(_currentEntry.Source.Name, _currentEntry.FullName, action);
        if (!_origins.TryGetValue(key, out var origins))
            _origins[key] = origins = [];
        origins.Add(origin);
    }

    /// <summary>
    /// A GAMEMAPS/MAPHEAD pair to use in place of the game's own: the last source with both
    /// directly in maps/, named as the running release names them (maps/maphead.wl6 and
    /// maps/gamemaps.wl6). A source with only one of them is warned about and skipped.
    /// </summary>
    public (AssetSourceEntry Header, AssetSourceEntry Data)? FindMapFilePair(string headerName, string dataName)
    {
        (AssetSourceEntry Header, AssetSourceEntry Data)? pair = null;
        foreach (var files in _mapDataFiles.GroupBy(entry => entry.Source))
        {
            var header = files.LastOrDefault(entry => entry.Name.Equals(headerName, StringComparison.OrdinalIgnoreCase));
            var data = files.LastOrDefault(entry => entry.Name.Equals(dataName, StringComparison.OrdinalIgnoreCase));
            if (header != null && data != null)
                pair = (header, data);
            else if (header != null || data != null)
                Warn($"{files.Key.Name}: maps/{header?.Name ?? data!.Name} is left out: it needs maps/{(header == null ? headerName : dataName)} beside it");
        }

        return pair;
    }

    /// <summary>Each asset's history, by the same keys as GetAssets</summary>
    public Dictionary<string, List<AssetOrigin>> GetAssetOrigins() => _origins;

    /// <summary>The assets by key as they stand, references not loaded (for the tests' snapshots)</summary>
    internal IReadOnlyDictionary<string, Asset> PeekAssets() => _assets;

    private static string GetKey(string assetName, string assetType)
        => $"{assetType}:{assetName}".ToLowerInvariant();

    private static string GetAssetTypeName(Asset asset)
    {
        var type = asset.GetType();
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(AssetReference<>))
        {
            var genericType = type.GetGenericArguments()[0];
            return genericType.Name;
        }
        return type.Name;
    }

    public Dictionary<string, Asset> GetAssets()
    {
        var loadedAssets = new Dictionary<string, Asset>();
        foreach (var asset in _assets)
        {
            try
            {
                var assetValue = asset.Value;
                var assetType = assetValue.GetType();
                if (assetType.IsGenericType && assetType.GetGenericTypeDefinition() == typeof(AssetReference<>))
                {
                    // Use reflection to call Load() on AssetReference<T>
                    var loadMethod = assetType.GetProperty("Load")?.GetValue(assetValue) as Delegate;
                    if (loadMethod != null)
                    {
                        var loadedAsset = loadMethod.DynamicInvoke();
                        _assets[asset.Key] = (Asset)loadedAsset; // Replace reference with loaded asset
                        loadedAssets.Add(asset.Key, (Asset)loadedAsset);
                    }
                }
                else
                {
                    loadedAssets.Add(asset.Key, assetValue);
                }
            }
            catch (Exception e)
            {
                // Left out, so the game's own data file (a GAMEMAPS level, say) can fill in for it
                var reason = (e as System.Reflection.TargetInvocationException)?.InnerException?.Message ?? e.Message;
                var where = asset.Key;
                if (_origins.TryGetValue(asset.Key, out var origins) && origins.Count > 0)
                {
                    where = $"{origins[^1].Source}: {origins[^1].Path}";
                    origins[^1] = origins[^1] with { Action = AssetOrigin.LeftOut };
                }
                Warn($"{where} can't be loaded, so it's left out: {reason}");
                continue;
            }
        }

        return loadedAssets;
    }

    /// <summary>
    /// Loads an asset into memory, if already loaded, it simply returns the asset.
    /// If the asset is a reference, it will load the asset using the provided loader function
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="assetName"></param>
    /// <param name="assetType"></param>
    /// <returns></returns>
    /// <exception cref="KeyNotFoundException"></exception>
    public T Load<T>(string assetName) where T : Asset
    {
        string assetType = typeof(T).Name;

        if (string.IsNullOrWhiteSpace(assetName))
        {
            throw new ArgumentException($"Asset name cannot be empty. Asset Type: {assetType}", nameof(assetName));
        }

        var key = GetKey(assetName, assetType);

        // TODO: Determine if this should just return null if not found, or throw
        if (!_assets.TryGetValue(key, out var asset))
        {
            throw new KeyNotFoundException($"Asset with name {assetName} not found.");
        }

        if (asset is AssetReference<T>)
        {
            var typedAsset = (AssetReference<T>)asset;
            var loadedAsset = typedAsset.Load();
            _assets[key] = loadedAsset; // Replace reference with loaded asset
            return loadedAsset;
        }

        return (T)asset;
    }

    private static string GetAssetReadyName(string fullName, bool ignoreFirstDirectory = false)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return string.Empty;

        var stripExtension = fullName.LastIndexOf('.');

        if (stripExtension >= 0)
            fullName = fullName.Substring(0, stripExtension);

        var fullAssetName = fullName.Replace('\\', '/').Trim().ToLowerInvariant();
        if (ignoreFirstDirectory)
        {
            var parts = fullAssetName.Split('/');
            if (parts.Length > 1)
            {
                fullAssetName = string.Join("/", parts.Skip(1));
            }
        }
        return fullAssetName;
    }

    public static string GetPackUniqueAssetName(string fullname)
    {
        var directory = Path.GetDirectoryName(fullname) ?? "";
        var parts = directory.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return string.Join("/", parts.Skip(1).Append(parts[0]));
    }
}
