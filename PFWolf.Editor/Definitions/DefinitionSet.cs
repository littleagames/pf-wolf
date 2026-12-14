using PFWolf.Assets.Sounds;
using PFWolf.Assets;
using PFWolf.Definitions;
using PFWolf.Editor.Data;
using PFWolf.Loaders;
using PFWolf.Managers;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Editor.Definitions;

/// <summary>A definition the editor lists: its key path in the merged document, its name, and what it's listed under</summary>
public sealed record DefinitionEntry(IReadOnlyList<string> Path, string Name, string Group)
{
    public override string ToString() => Name;
}

/// <summary>
/// A change worked out, ready to save: the file it goes in, the value it sets there (null takes
/// the key out), the file's new text, and what the editor should know (a later file that
/// changes the same definition, say)
/// </summary>
public sealed record DefinitionWrite(DefinitionFile File, IReadOnlyList<string> Path, YamlNode? Value, string NewText, IReadOnlyList<string> Notes);

/// <summary>
/// The files of one kind of definition, in the order the game loads them (pfwolf.pk3's, then
/// each mod's), and what they merge into: the game's own rules for pfwolf.pk3's files (actordefs
/// class by class, mapdefs entry by entry, game-info all the way down) and a mod's laid over
/// those all the way down. Every file's part in a definition can be found, and a change to a
/// definition worked out as the least that does it: in a mod, the keys that differ from what
/// the files before it make (keys taken out tagged !remove). pfwolf.pk3's own files are
/// read-only: changes only ever go in a mod.
/// </summary>
public sealed class DefinitionSet
{
    private static readonly FieldSchema MapDefsSchema = FieldSchema.For(typeof(MapObjectTranslationAsset));

    /// <summary>The key a spritedefs file keeps its scales under</summary>
    public const string SpriteScalesKey = "scales";

    private YamlMappingNode? _merged, _mergedBase;

    public DefinitionSet(DefinitionKind kind, string packId, IReadOnlyList<DefinitionFile> files)
    {
        Kind = kind;
        PackId = packId;
        Files = files;
        foreach (var file in files)
            CheckReads(file);
    }

    public DefinitionKind Kind { get; }
    public string PackId { get; }

    /// <summary>Every file, in load order; those with an Error are left out of the merge, as the game leaves them out</summary>
    public IReadOnlyList<DefinitionFile> Files { get; }

    /// <summary>
    /// The files of a kind the loaded game has: pfwolf.pk3's that went into its assets (the
    /// running pack's and the base packs' it's built on), then each mod's, as they are now
    /// </summary>
    public static DefinitionSet Load(GameContent content, DefinitionKind kind)
    {
        var files = new List<DefinitionFile>();
        var basePk3 = new Pk3AssetSource(Path.Combine(content.GameFolder, AssetManager.BasePk3FileName));
        void AddBase(string path, string layer = "")
        {
            if (!files.Any(file => file.Is(null, path)))
                files.Add(DefinitionFile.Read(basePk3, null, path, layer));
        }

        if (kind == DefinitionKind.GamePackInfo)
            AddBase("gamepacks/gamepack-info.yaml");
        else
        {
            foreach (var (assetName, assetType, layer) in BaseAssets(kind, content.PackId))
            {
                var origins = content.Assets.FindAssetOrigins(assetName)
                    .Where(asset => asset.Type == assetType)
                    .SelectMany(asset => asset.Origins)
                    .Where(origin => origin.Action != AssetOrigin.LeftOut && origin.Source.Equals(basePk3.Name, StringComparison.OrdinalIgnoreCase));
                foreach (var origin in origins)
                    AddBase(origin.Path, layer);
            }
        }

        var packs = PacksOf(content);
        foreach (var mod in content.Assets.LoadedMods)
            files.AddRange(ReadModFiles(kind, mod.FullPath, packs));
        return new DefinitionSet(kind, content.PackId, files);
    }

    /// <summary>The game's pack and the packs it's built on, nearest first (spear-demo, spear, wolf3d)</summary>
    public static IReadOnlyList<string> PacksOf(GameContent content)
        => new[] { content.PackId }
            .Concat(content.Find<GamePackInfoAsset>("gamepack-info")?.GetBasePackChain(content.Game.ReleaseId) ?? [])
            .Where(pack => !string.IsNullOrWhiteSpace(pack))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// A mod's files of a kind, read again (as it is now, saved to since it loaded or not), in the
    /// order the game loads them: its root file, then its own for one game in gamepacks/{pack}/
    /// for the game's packs (<paramref name="packs"/>, nearest first), the farthest first, so the
    /// running pack's has the last say (PfWolfPk3Loader.LoadModEntries)
    /// </summary>
    public static IEnumerable<DefinitionFile> ReadModFiles(DefinitionKind kind, string modPath, IReadOnlyList<string>? packs = null)
    {
        var source = ModSource.TryOpen(modPath, [])?.Source;
        if (source == null)
            yield break;
        var paths = source.EntryPaths.ToList();
        foreach (var path in DefinitionKinds.InLoadOrder(paths.Where(path => DefinitionKinds.IsModFile(kind, path))))
            yield return DefinitionFile.Read(source, modPath, path, DefinitionKinds.ModLayer(kind, path));
        foreach (var pack in (packs ?? []).Reverse())
        {
            foreach (var path in DefinitionKinds.InLoadOrder(paths.Where(path => DefinitionKinds.IsModPackFile(kind, path, pack))))
                yield return DefinitionFile.Read(source, modPath, path, DefinitionKinds.ModLayer(kind, path));
        }
    }

    // The assets pfwolf.pk3's files of a kind load into, and the type they're read as
    private static IEnumerable<(string Name, string Type, string Layer)> BaseAssets(DefinitionKind kind, string packId) => kind switch
    {
        DefinitionKind.GameInfo => [($"{packId}/game-info", nameof(GameInfoAsset), "")],
        DefinitionKind.Factions => [($"{packId}/factions", nameof(FactionsAsset), "")],
        DefinitionKind.Elevator => [($"{packId}/elevator", nameof(ElevatorAsset), "")],
        DefinitionKind.Presenter => [($"{packId}/presenter", nameof(PresenterAsset), "")],
        DefinitionKind.Particles => [($"{packId}/particles", nameof(ParticlesAsset), "")],
        DefinitionKind.Intermission => [($"{packId}/intermission", nameof(IntermissionAsset), "")],
        DefinitionKind.Fonts => [($"{packId}/fonts", nameof(FontDefinitionsAsset), "")],
        DefinitionKind.StatusBar => [($"{packId}/statusbar", nameof(StatusBarAsset), "")],
        DefinitionKind.FullScreenBar => [($"{packId}/statusbar-fullscreen", nameof(StatusBarAsset), "")],
        DefinitionKind.HudMessages => [($"{packId}/hud-messages", nameof(HudMessageStylesAsset), "")],
        DefinitionKind.Colors => [($"{packId}/colors", nameof(ColorThemeAsset), "")],
        DefinitionKind.Translations => [($"{packId}/translations", nameof(TranslationsAsset), "")],
        DefinitionKind.Movies => [($"{packId}/movies", nameof(MoviesAsset), "")],
        DefinitionKind.Sounds =>
        [
            ("sound-seq", nameof(SoundSequenceAsset), DefinitionFile.SharedLayer),
            ($"{packId}/sound-seq", nameof(SoundSequenceAsset), ""),
        ],
        DefinitionKind.Language =>
        [
            ($"language/{LanguageSchema.Language}", nameof(LanguageAsset), DefinitionFile.SharedLayer),
            ($"{packId}/language/{LanguageSchema.Language}", nameof(LanguageAsset), ""),
        ],
        DefinitionKind.Actors =>
        [
            ("actordefs", nameof(ActorTranslationAsset), DefinitionFile.SharedLayer),
            ($"{packId}/actordefs", nameof(ActorTranslationAsset), ""),
        ],
        DefinitionKind.MapDefs => [($"{packId}/mapdefs", nameof(MapObjectTranslationAsset), "")],
        DefinitionKind.Animations =>
        [
            ("animdefs", nameof(AnimationDefinitionsAsset), DefinitionFile.SharedLayer),
            ($"{packId}/animdefs", nameof(AnimationDefinitionsAsset), ""),
        ],
        DefinitionKind.Graphics =>
        [
            ("graphicdefs", nameof(GraphicDefinitionsAsset), DefinitionFile.SharedLayer),
            ($"{packId}/graphicdefs", nameof(GraphicDefinitionsAsset), ""),
        ],
        DefinitionKind.SpriteScales =>
        [
            ("spritedefs", nameof(SpriteDefinitionsAsset), DefinitionFile.SharedLayer),
            ($"{packId}/spritedefs", nameof(SpriteDefinitionsAsset), ""),
        ],
        _ => [],
    };

    // A file that's YAML but can't be read as its kind is left out too (the game leaves out a mod's)
    private void CheckReads(DefinitionFile file)
    {
        if (file.Tree == null || file.Error != null)
            return;
        if (DefinitionKinds.Check(Kind, YamlTree.ToText(YamlTree.WithoutMergeTags(file.Tree))) is { } error)
            file.SetReadError(error);
    }

    //
    // Merging
    //

    /// <summary>What every file makes, mods and all: what the game plays</summary>
    public YamlMappingNode Merged => _merged ??= Replay(Files);

    /// <summary>What pfwolf.pk3's files make on their own, which the mods change</summary>
    public YamlMappingNode MergedBase => _mergedBase ??= Replay(Files.Where(file => file.IsBase));

    /// <summary>What these files make, merged as the game merges them</summary>
    public YamlMappingNode Replay(IEnumerable<DefinitionFile> files)
    {
        var (shared, pack) = ReplayLayers(files);
        if (Kind is DefinitionKind.Animations or DefinitionKind.Graphics or DefinitionKind.Language)
        {
            // The pack's animation, picture or string replaces a shared one of the same name
            // (AssetManager.BuildAnimations, BuildCroppedGraphics, LanguageStrings.Load)
            var animations = (YamlMappingNode)YamlNodes.Clone(shared);
            foreach (var (key, value) in pack.Children)
                YamlTree.Set(animations, key, value);
            return animations;
        }
        if (Kind == DefinitionKind.Sounds)
        {
            // The pack's sound replaces a shared one of the same name whole (AudioManager.Resolve)
            var sounds = (YamlMappingNode)YamlNodes.Clone(shared);
            if (YamlNodes.Get(pack, [SoundSchema.SoundInfoKey]) is YamlMappingNode packSounds)
            {
                if (YamlNodes.Get(sounds, [SoundSchema.SoundInfoKey]) is not YamlMappingNode sharedSounds)
                    YamlTree.Set(sounds, new YamlScalarNode(SoundSchema.SoundInfoKey), sharedSounds = new YamlMappingNode());
                foreach (var (key, value) in packSounds.Children)
                    YamlTree.Set(sharedSounds, key, value);
            }
            return sounds;
        }
        if (Kind == DefinitionKind.SpriteScales)
        {
            // The pack's scales go over the shared ones scale by scale (AssetManager.BuildSpriteScales)
            var scales = (YamlMappingNode)YamlNodes.Clone(shared);
            YamlTree.DeepMerge(scales, pack);
            return scales;
        }
        if (Kind != DefinitionKind.Actors)
            return pack;

        // A pack's class replaces a shared one of the same name, or with extend: true changes it (ActorData.Combine)
        var combined = (YamlMappingNode)YamlNodes.Clone(shared);
        ActorTranslationAsset.MergeYaml(combined, pack, deep: false);
        return combined;
    }

    /// <summary>The shared actordefs and the pack's (for other kinds, all in the second)</summary>
    private (YamlMappingNode Shared, YamlMappingNode Pack) ReplayLayers(IEnumerable<DefinitionFile> files)
    {
        var shared = new YamlMappingNode();
        var pack = new YamlMappingNode();
        foreach (var file in files)
        {
            if (file.Tree == null || file.Error != null)
                continue;
            // Merged from a copy: the merge puts the file's own nodes into what it makes, and later files change those
            var tree = (YamlMappingNode)YamlNodes.Clone(file.Tree);
            if (Kind == DefinitionKind.MapDefs)
                MapDefsShorthand.Expand(tree);   // as the loader does, so a mod's entry merges over each
            else if (Kind == DefinitionKind.GameInfo)
                GameInfoFormerKeys.Rename(tree);    // keys as written before 0.9.5 in their groups, as the loader reads them
            var target = file.Layer == DefinitionFile.SharedLayer ? shared : pack;
            switch (Kind)
            {
                case DefinitionKind.GameInfo:
                case DefinitionKind.Factions:
                case DefinitionKind.Particles:
                    // laid over its base pack's all the way down, as the loader does
                    YamlTree.DeepMerge(target, tree);
                    break;
                case DefinitionKind.MapDefs:
                case DefinitionKind.Elevator:
                case DefinitionKind.Presenter:
                case DefinitionKind.Intermission:
                case DefinitionKind.SpriteScales:
                case DefinitionKind.Sounds:
                    // a pack's own replace its base pack's two keys down (a section's fields), as the loader does
                    if (file.IsBase)
                        YamlTree.MergeLevels(target, tree, 2);
                    else
                        YamlTree.DeepMerge(target, tree);
                    break;
                case DefinitionKind.Animations:
                case DefinitionKind.Graphics:
                case DefinitionKind.Fonts:
                case DefinitionKind.StatusBar:
                case DefinitionKind.FullScreenBar:
                case DefinitionKind.HudMessages:
                case DefinitionKind.Colors:
                case DefinitionKind.Translations:
                case DefinitionKind.Language:
                case DefinitionKind.Movies:
                    // pfwolf.pk3's files replace entries name by name; a mod's merge all the way down
                    if (file.IsBase)
                        YamlTree.MergeLevels(target, tree, 1);
                    else
                        YamlTree.DeepMerge(target, tree);
                    break;
                case DefinitionKind.Actors:
                    ActorTranslationAsset.MergeYaml(target, tree, deep: !file.IsBase);
                    break;
                default:
                    // The releases: a mod's games are added, but it can't change pfwolf.pk3's
                    foreach (var (key, value) in YamlTree.WithoutMergeTags(tree).Children)
                    {
                        if (file.IsBase || YamlTree.FindKey(target, key) == null)
                            YamlTree.Set(target, key, value);
                    }
                    break;
            }
        }
        return (shared, pack);
    }

    //
    // Entries
    //

    /// <summary>
    /// The definitions listed: game-info's sections, the releases, the actor classes, and each
    /// mapdefs table's entries (or the table, for one of single values: floors, map-info)
    /// </summary>
    public IReadOnlyList<DefinitionEntry> Entries(bool baseOnly)
    {
        var merged = baseOnly ? MergedBase : Merged;
        var entries = new List<DefinitionEntry>();
        foreach (var (key, value) in merged.Children)
        {
            if (key is not YamlScalarNode { Value: { } name })
                continue;

            // Each sprite's scale on its own, under the file they last come from
            if (Kind == DefinitionKind.SpriteScales)
            {
                if (name.Equals(SpriteScalesKey, StringComparison.OrdinalIgnoreCase) && value is YamlMappingNode scales)
                {
                    foreach (var (spriteKey, _) in scales.Children)
                    {
                        if (spriteKey is YamlScalarNode { Value: { } sprite })
                            entries.Add(new DefinitionEntry([name, sprite], sprite, LastFileDefining([name, sprite], baseOnly)?.SourceName ?? ""));
                    }
                }
                continue;
            }

            // Each sound on its own, under the game pack whose sound it is, else the file it last comes from
            if (Kind == DefinitionKind.Sounds)
            {
                if (name.Equals(SoundSchema.SoundInfoKey, StringComparison.OrdinalIgnoreCase) && value is YamlMappingNode sounds)
                {
                    foreach (var (soundKey, _) in sounds.Children)
                    {
                        if (soundKey is YamlScalarNode { Value: { } sound })
                            entries.Add(new DefinitionEntry([name, sound], sound, SoundGroup([name, sound], baseOnly)));
                    }
                }
                continue;
            }

            // flats is a record of tables (floor, ceiling), listed whole so they show inside it
            if (Kind == DefinitionKind.MapDefs && value is YamlMappingNode { Children.Count: > 0 } table
                && table.Children.Values.All(child => child is YamlMappingNode)
                && MapDefsSchema.Field(name) is not { Type: FieldType.Record })
            {
                foreach (var (entryKey, _) in table.Children)
                {
                    if (entryKey is YamlScalarNode { Value: { } id })
                        entries.Add(new DefinitionEntry([name, id], id, name));
                }
                continue;
            }

            var group = Kind switch
            {
                // (a movie under the game pack whose it is: Planet Strike's ending, Blake Stone's others)
                DefinitionKind.Language or DefinitionKind.Movies => LanguageGroup(LastFileDefining([name], baseOnly)),
                DefinitionKind.Actors or DefinitionKind.GamePackInfo or DefinitionKind.Animations or DefinitionKind.Graphics or DefinitionKind.Fonts
                    or DefinitionKind.StatusBar or DefinitionKind.FullScreenBar or DefinitionKind.HudMessages or DefinitionKind.Colors or DefinitionKind.Translations
                    => LastFileDefining([name], baseOnly)?.SourceName ?? "",
                _ => "",
            };
            entries.Add(new DefinitionEntry([name], name, group));
        }
        return entries;
    }

    /// <summary>The value a definition has: as the game has it, or (base only) as pfwolf.pk3's files alone make it</summary>
    public YamlNode? ValueOf(IReadOnlyList<string> path, bool baseOnly) => YamlNodes.Get(baseOnly ? MergedBase : Merged, path);

    // mapdefs files with their short forms written out, as the game reads them (MapDefsShorthand),
    // and game-info files with their former keys in their groups (GameInfoFormerKeys)
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DefinitionFile, YamlMappingNode> _expanded = new();

    /// <summary>
    /// A file's own say in a definition, as the game reads the file: for mapdefs, an id the file
    /// gives in a range (things 108-115) is one it has; for game-info, a setting it gives by its
    /// former key (death-fade-style for fades death style)
    /// </summary>
    private YamlNode? Own(DefinitionFile file, IReadOnlyList<string> path)
    {
        if (Kind == DefinitionKind.GameInfo && file.Tree != null && HasFormerKeys(file))
            return YamlNodes.Get(_expanded.GetValue(file, f =>
            {
                var tree = (YamlMappingNode)YamlNodes.Clone(f.Tree!);
                GameInfoFormerKeys.Rename(tree);
                return tree;
            }), path);
        if (Kind != DefinitionKind.MapDefs || file.Tree == null || !InRange(file, path))
            return YamlNodes.Get(file.Tree, path);
        var expanded = _expanded.GetValue(file, f =>
        {
            var tree = (YamlMappingNode)YamlNodes.Clone(f.Tree!);
            try
            {
                MapDefsShorthand.ExpandRanges(tree);
            }
            catch (FormatException)
            {
                // A range written wrong: the file doesn't read (CheckReads), so it has no say
            }
            return tree;
        });
        return YamlNodes.Get(expanded, path);
    }

    // A game-info file with settings by their keys before 0.9.5 (death-fade-style)
    private static bool HasFormerKeys(DefinitionFile file)
        => file.Tree?.Children.Keys.Any(key => key is YamlScalarNode { Value: { } name } && GameInfoFormerKeys.Moves.ContainsKey(name)) == true;

    /// <summary>
    /// A mod's game-info file about to be changed, with its settings by former keys
    /// (death-fade-style) written the grouped way (fades: death: style), so the change goes in
    /// beside them; the file as it is when it has none
    /// </summary>
    private DefinitionFile Migrated(DefinitionFile target, List<string> notes)
    {
        if (Kind != DefinitionKind.GameInfo || target.IsNew || target.Error != null || !HasFormerKeys(target))
            return target;
        var text = target.Text;
        var moved = new List<string>();
        foreach (var (key, value) in target.Tree!.Children.ToList())
        {
            if (key is not YamlScalarNode { Value: { } name } || !GameInfoFormerKeys.Moves.TryGetValue(name, out var path))
                continue;
            text = YamlText.Sync(text, [name], null);
            if (YamlNodes.Get(target.Tree, path) == null)
                text = YamlText.Sync(text, path, value);
            moved.Add(name);
        }
        notes.Add($"{target.Label}'s {string.Join(", ", moved)} {(moved.Count == 1 ? "is" : "are")} written the way game-info groups them now");
        return target.WithText(text);
    }

    /// <summary>Whether a mapdefs file gives the entry at <paramref name="path"/> (things 110) in a range of ids (108-115)</summary>
    private static bool InRange(DefinitionFile file, IReadOnlyList<string> path)
        => path.Count >= 2 && int.TryParse(path[1], out var id)
           && MapDefsShorthand.RangeTables.Contains(path[0], StringComparer.OrdinalIgnoreCase)
           && YamlNodes.Get(file.Tree, [path[0]]) is YamlMappingNode table
           && table.Children.Keys.Any(key => MapDefsShorthand.Range((key as YamlScalarNode)?.Value) is { } range && id >= range.First && id <= range.Last);

    /// <summary>The files that have a part in a definition, in load order (the last one's is used, or merged over the rest)</summary>
    public IReadOnlyList<DefinitionFile> FilesDefining(IReadOnlyList<string> path, bool baseOnly = false)
        => Files.Where(file => (!baseOnly || file.IsBase) && file.Error == null && Own(file, path) != null).ToList();

    // A string's group: the mod it's from, else "every game" for the shared ones, else the pack's
    private static string LanguageGroup(DefinitionFile? file)
        => file == null ? ""
           : !file.IsBase ? file.SourceName
           : file.Layer == DefinitionFile.SharedLayer ? "every game"
           : file.EntryPath.Replace('\\', '/').Split('/') is ["gamepacks", var pack, ..] ? pack : file.SourceName;

    // A sound's group: the game pack whose own it is (it wins over every shared one), else as a language string's
    private string SoundGroup(IReadOnlyList<string> path, bool baseOnly)
    {
        var files = FilesDefining(path, baseOnly);
        return LanguageGroup(files.LastOrDefault(file => file.Layer != DefinitionFile.SharedLayer) ?? files.LastOrDefault());
    }

    /// <summary>
    /// For a sound, pfwolf.pk3's game pack file that has it: it wins over every
    /// sounds/sound-seq.yaml, a mod's too (AudioManager.Resolve), so a mod changes it in its own
    /// gamepacks/{pack}/sound-seq.yaml. Null for one no pack has, and for the other kinds.
    /// </summary>
    public DefinitionFile? PackSoundFile(IReadOnlyList<string> path)
        => Kind == DefinitionKind.Sounds && path.Count >= 2
            ? FilesDefining(path).LastOrDefault(file => file.IsBase && file.Layer != DefinitionFile.SharedLayer)
            : null;

    /// <summary>The mod file a change to a sound goes in (one a game pack has: the mod's gamepacks/{pack}/sound-seq.yaml)</summary>
    public string ModSoundFile(IReadOnlyList<string> path)
        => PackSoundFile(path) is { } packFile ? $"gamepacks/{DefinitionKinds.ModPackOf(packFile.EntryPath) ?? PackId}/{PfWolfPk3Loader.PackSoundSeqFile}" : DefinitionKinds.ModRootFile(Kind)!;

    private DefinitionFile? LastFileDefining(IReadOnlyList<string> path, bool baseOnly = false) => FilesDefining(path, baseOnly).LastOrDefault();

    /// <summary>A copy with a file's text changed (as saved), or a new file added after its mod's others</summary>
    public DefinitionSet With(DefinitionFile file)
    {
        var files = Files.ToList();
        int index = files.FindIndex(existing => existing.Is(file.ModPath, file.EntryPath));
        if (index >= 0)
            files[index] = file;
        else
        {
            int last = files.FindLastIndex(existing => DefinitionFile.SameMod(existing.ModPath, file.ModPath));
            files.Insert(last >= 0 ? last + 1 : files.Count, file);
        }
        return new DefinitionSet(Kind, PackId, files);
    }

    //
    // Changes
    //

    /// <summary>
    /// Works out how to save a definition as edited (null: taken out) into the mod
    /// <paramref name="modPath"/> (pfwolf.pk3's own files are read-only). Throws
    /// InvalidDataException when the result wouldn't read as the game reads it.
    /// </summary>
    /// <param name="edited">The definition as it should be: all of it as the game would have it</param>
    public DefinitionWrite PlanWrite(IReadOnlyList<string> path, YamlNode? edited, string modPath)
    {
        if (path.Count == 0)
            throw new ArgumentException("A definition needs a key path", nameof(path));
        // The game would leave a bad scale out (with a warning): it isn't saved
        if (Kind == DefinitionKind.SpriteScales && path.Count == 2 && edited is YamlScalarNode scale
            && DefinitionKinds.CheckScale(path[1], scale.Value) is { } badScale)
            throw new InvalidDataException(badScale);
        // A color that doesn't read stops the game loading: it isn't saved
        if (Kind == DefinitionKind.Colors && path.Count == 1 && edited is YamlScalarNode color
            && ColorsSchema.Check(path[0], color.Value) is { } badColor)
            throw new InvalidDataException(badColor);
        // A range the game can't read is left out with a warning: it isn't saved
        if (Kind == DefinitionKind.Translations && path.Count == 1 && edited is YamlSequenceNode ranges
            && ColorTranslationSchema.Problems(path[0], ranges.Children.Select(range => (range as YamlScalarNode)?.Value)) is [var badRange, ..])
            throw new InvalidDataException(badRange);

        var target = ModTarget(path, modPath);
        if (target.Error != null && !target.IsNew)
            throw new InvalidDataException($"{target.Label} doesn't read, so the editor can't change it: fix it in its YAML first. {target.Error}");

        var notes = new List<string>();
        var before = FilesBefore(target).ToList();
        target = Migrated(target, notes);
        var existing = YamlNodes.Get(target.Tree, path);
        // What the files before it make of the definition (for extend: true, what it changes);
        // for an id the file gives in a range, with the range's laid over that, as its own is
        var baseFiles = Kind == DefinitionKind.MapDefs && !target.IsNew && target.Error == null && InRange(target, path)
            ? [.. before, existing == null ? target : target.WithText(YamlText.Sync(target.Text, path, null))]
            : before;
        var baseValue = YamlNodes.Get(Replay(baseFiles), path);
        YamlNode? value;
        if (Kind == DefinitionKind.GamePackInfo)
            value = edited;
        else
        {
            // What differs from the files before it; for a class, from the pack's own
            // (a pack class of the name replaces a shared one whole)
            // (and for an animation: a mod's go in with the pack's, whose replace shared ones whole)
            var overlayBase = Kind is DefinitionKind.Actors or DefinitionKind.Animations or DefinitionKind.Graphics
                ? YamlNodes.Get(ReplayLayers(before).Pack, path)
                : baseValue;
            value = ActorOverlay(existing, baseValue, edited, path) ?? YamlNodes.Overlay(overlayBase, edited, path.Count);
        }

        return Finish(target, path, value, notes);
    }

    /// <summary>
    /// Works out taking a mod's own say in a definition out of it (its file's part, not a
    /// !remove), so the definition is what the files before the mod make it
    /// </summary>
    public DefinitionWrite PlanTakeOut(IReadOnlyList<string> path, string modPath)
    {
        var found = ModTarget(path, modPath);
        if (Kind == DefinitionKind.MapDefs && !found.IsNew && InRange(found, path))
            throw new InvalidDataException($"{YamlNodes.Describe(path)} is one of a range of ids in {found.Label}: change the range in its YAML");
        if (found.IsNew || Own(found, path) == null)
            throw new InvalidDataException($"{Path.GetFileName(modPath.TrimEnd('\\', '/'))} doesn't change {YamlNodes.Describe(path)}");
        // Its root file and one for a game (gamepacks/wolf3d/) can both have it: one at a time
        var others = Files.Where(file => DefinitionFile.SameMod(file.ModPath, modPath) && file != found && file.Error == null
                                         && Own(file, path) != null).ToList();
        List<string> notes = others.Count == 0 ? [] :
            [$"{string.Join(", ", others.Select(file => file.EntryPath.Replace('\\', '/')))} in the mod changes it too: take it out again for that"];
        return Finish(Migrated(found, notes), path, null, notes);
    }

    /// <summary>
    /// Works out copying a definition whole, as the game has it now, into a mod (the file of it
    /// the mod would save it in), so it can be changed there. Throws InvalidDataException when it
    /// can't be: the mod has its own of it already (that's what to edit), the game has none, or
    /// it's one of pfwolf.pk3's games, which a mod can't change.
    /// </summary>
    public DefinitionWrite PlanCopyToMod(IReadOnlyList<string> path, string modPath)
    {
        if (path.Count == 0)
            throw new ArgumentException("A definition needs a key path", nameof(path));
        var modName = Path.GetFileName(modPath.TrimEnd('\\', '/'));
        if (ModChanges(path, modPath))
            throw new InvalidDataException($"{modName} has its own {YamlNodes.Describe(path)} already");
        if (YamlNodes.Get(Merged, path) is not { } value)
        {
            // A game-info section the game doesn't set (a standalone game has none of Wolf3D's):
            // the mod gets one to fill in
            if (DefinitionKinds.SectionsType(Kind) is { } record && path.Count == 1 && SectionsSchema(record).Field(path[0]) is { } section)
                return Finish(ModTarget(path, modPath), path, section.StarterValue(), [$"The game had no {path[0]}: it's started in {modName} for you to fill in"]);
            throw new InvalidDataException($"The game has no {YamlNodes.Describe(path)} to copy");
        }
        if (Kind == DefinitionKind.GamePackInfo)
            throw new InvalidDataException("A mod can't change pfwolf.pk3's games; its own gamepack-info.yaml adds games of its own (New…)");

        return Finish(ModTarget(path, modPath), path, YamlNodes.Clone(YamlTree.WithoutMergeTags(value)), []);
    }

    private static readonly Dictionary<Type, FieldSchema> _sectionsSchemas = [];
    private static FieldSchema SectionsSchema(Type record) =>
        _sectionsSchemas.TryGetValue(record, out var schema) ? schema : _sectionsSchemas[record] = FieldSchema.For(record);

    /// <summary>The mod's file with its own of a definition, or null when it has none</summary>
    public DefinitionFile? ModFileDefining(IReadOnlyList<string> path, string modPath)
        => Files.LastOrDefault(file => DefinitionFile.SameMod(file.ModPath, modPath) && file.Error == null && Own(file, path) != null);

    /// <summary>Whether a mod has a say in a definition</summary>
    public bool ModChanges(IReadOnlyList<string> path, string modPath)
        => Files.Any(file => DefinitionFile.SameMod(file.ModPath, modPath) && file.Error == null && Own(file, path) != null);

    // The file's new text with the value set, checked as the game would read it
    private DefinitionWrite Finish(DefinitionFile target, IReadOnlyList<string> path, YamlNode? value, List<string> notes)
    {
        var newText = YamlText.Sync(target.Text, path, value);
        var changed = target.WithText(newText);
        if (changed.Error != null)
            throw new InvalidDataException($"The change doesn't make {target.Label} YAML the editor can read: {changed.Error}");

        // What the game would make of it
        var after = With(changed);
        var savedFile = after.Files.First(file => file.Is(changed.ModPath, changed.EntryPath));
        if (savedFile.Error != null)
            throw new InvalidDataException($"{target.Label} wouldn't read as {DefinitionKinds.Title(Kind).ToLowerInvariant()}: {savedFile.Error}");
        if (DefinitionKinds.Check(Kind, YamlTree.ToText(after.Merged)) is { } error)
            throw new InvalidDataException($"With the change, the {DefinitionKinds.Title(Kind).ToLowerInvariant()} wouldn't read: {error}");

        // A file loaded after it that has its own say
        int targetIndex = after.Files.ToList().IndexOf(savedFile);
        foreach (var later in after.Files.Skip(targetIndex + 1))
        {
            if (later.Error == null && Own(later, path) != null)
                notes.Add($"{later.Label} is loaded after it and changes {YamlNodes.Describe(path)} too, so that's what the game has");
        }

        return new DefinitionWrite(target, path, value, newText, notes);
    }

    /// <summary>
    /// For a class written with extend: true, which changes the class before it rather than
    /// replacing it: its properties and states by name, and its flags added (~FLAG takes one
    /// away). Null for anything else.
    /// </summary>
    private YamlNode? ActorOverlay(YamlNode? existing, YamlNode? baseValue, YamlNode? edited, IReadOnlyList<string> path)
    {
        if (Kind != DefinitionKind.Actors || path.Count != 1 || existing is not YamlMappingNode existingClass
            || !IsExtend(existingClass) || edited is not YamlMappingNode editedClass)
            return null;

        // properties and states are merged a key down; anything below that is replaced
        var overlay = YamlNodes.Overlay(baseValue, edited, depth: 1, wholeAtDepth: 3) as YamlMappingNode ?? new YamlMappingNode();
        overlay.Children.Remove(YamlNodes.FindKey(overlay, "extend") ?? new YamlScalarNode("\0"));
        var extend = new YamlMappingNode { { "extend", "true" } };
        foreach (var (key, value) in overlay.Children)
            extend.Children.Add(key, value);

        // Flags are added to the class's: the ones taken out are written ~FLAG
        if (YamlNodes.FindKey(extend, "flags") is { } flagsKey)
        {
            var had = Flags(YamlNodes.Get(baseValue, ["flags"]));
            var now = Flags(YamlNodes.Get(editedClass, ["flags"]));
            var written = now.Where(flag => !had.Contains(flag, StringComparer.OrdinalIgnoreCase))
                .Concat(had.Where(flag => !now.Contains(flag, StringComparer.OrdinalIgnoreCase)).Select(flag => "~" + flag))
                .Select(flag => (YamlNode)new YamlScalarNode(flag))
                .ToList();
            if (written.Count == 0)
                extend.Children.Remove(flagsKey);
            else
                extend.Children[flagsKey] = new YamlSequenceNode(written) { Style = YamlDotNet.Core.Events.SequenceStyle.Flow };
        }
        return extend;
    }

    // The files loaded before one (for a new one, before where it would go: after its mod's others)
    private IEnumerable<DefinitionFile> FilesBefore(DefinitionFile target)
    {
        int index = Files.ToList().IndexOf(target);
        if (index < 0)
        {
            int last = Files.ToList().FindLastIndex(file => DefinitionFile.SameMod(file.ModPath, target.ModPath));
            index = last >= 0 ? last + 1 : Files.Count;
        }
        return Files.Take(index);
    }

    private static List<string> Flags(YamlNode? node)
        => node is YamlSequenceNode sequence ? sequence.Children.OfType<YamlScalarNode>().Select(flag => flag.Value ?? "").ToList() : [];

    private static bool IsExtend(YamlMappingNode actor)
        => YamlNodes.Get(actor, ["extend"]) is YamlScalarNode { Value: var value } && bool.TryParse(value, out var extend) && extend;

    /// <summary>
    /// The mod file a definition goes in: the one of the mod that has it already, else its
    /// root file (game-info.yaml), its file with the mapdefs table, or a new one
    /// (actordefs/actors.yaml, mapdefs/TABLE.yaml)
    /// </summary>
    private DefinitionFile ModTarget(IReadOnlyList<string> path, string modPath)
    {
        var modFiles = Files.Where(file => DefinitionFile.SameMod(file.ModPath, modPath)).ToList();
        if (Kind == DefinitionKind.Sounds && PackSoundFile(path) != null)
        {
            // One a game pack has wins over every sounds/sound-seq.yaml: it goes in the mod's file
            // for that pack (or another of the mod's for a pack, that has it already)
            var packPath = ModSoundFile(path);
            return modFiles.LastOrDefault(file => file.Layer != DefinitionFile.SharedLayer && file.Error == null && Own(file, path) != null)
                   ?? modFiles.FirstOrDefault(file => file.Is(modPath, packPath))
                   ?? new DefinitionFile(modPath, packPath, "", "", isNew: true);
        }
        if (DefinitionKinds.ModRootFile(Kind) is { } root)
        {
            // The one with the last say on it: a file for one game (gamepacks/wolf3d/colors.yaml)
            // comes after the root one, so a change saved into the root one wouldn't show
            // A game-info section none of the mod's files has goes in its part with that part of
            // game-info (a level in game-info/maps.yaml), as a mod splits it
            return modFiles.LastOrDefault(file => file.Error == null && Own(file, path) != null)
                   ?? (Kind == DefinitionKind.GameInfo && path.Count > 1
                       ? modFiles.LastOrDefault(file => file.Error == null && PfWolfPk3Loader.IsGameInfoPart(DefinitionKinds.ModPackOf(file.EntryPath) == null ? $"gamepacks/pack/{file.EntryPath}" : file.EntryPath)
                                                        && YamlNodes.Get(file.Tree, [path[0]]) != null)
                       : null)
                   ?? modFiles.FirstOrDefault(file => file.Is(modPath, root))
                   ?? new DefinitionFile(modPath, root, DefinitionKinds.ModLayer(Kind, root), "", isNew: true);
        }

        var defining = modFiles.LastOrDefault(file => Own(file, path) != null)
                       ?? (Kind is DefinitionKind.MapDefs or DefinitionKind.SpriteScales
                           ? modFiles.LastOrDefault(file => YamlNodes.Get(file.Tree, [path[0]]) != null)
                           : null);
        if (defining != null)
            return defining;

        var name = Kind switch
        {
            DefinitionKind.Actors => "actordefs/actors.yaml",
            DefinitionKind.Animations => "animdefs/animdefs.yaml",
            DefinitionKind.Graphics => "graphicdefs/graphicdefs.yaml",
            DefinitionKind.SpriteScales => "spritedefs/spritedefs.yaml",
            _ => $"mapdefs/{FileNameFor(path[0])}.yaml",
        };
        return modFiles.FirstOrDefault(file => file.Is(modPath, name)) ?? new DefinitionFile(modPath, name, "", "", isNew: true);
    }

    private static string FileNameFor(string key)
    {
        var name = new string(key.Select(c => char.IsLetterOrDigit(c) || c == '-' ? char.ToLowerInvariant(c) : '-').ToArray()).Trim('-');
        return name.Length > 0 ? name : "mapdefs";
    }
}
