using PFWolf.Assets;

namespace PFWolf.Loaders;

/// <summary>
/// A mod's modinfo.yaml, at the root of its pk3 or folder. Every field is optional.
/// </summary>
public record ModInfo
{
    /// <summary>The mod's name as the game shows it (the signon screen, the mods console command); left out, its file or folder name</summary>
    public string? Name { get; init; }

    /// <summary>The mod's own version ("1.0"), listed after its name by the mods console command</summary>
    public string? Version { get; init; }

    /// <summary>Who made the mod, listed after its name by the mods console command</summary>
    public string? Author { get; init; }

    /// <summary>What the mod does, in a sentence or two</summary>
    public string? Description { get; init; }

    /// <summary>Game packs the mod is made for ("wolf3d", "spear"); it loads in any when unset</summary>
    public List<string>? GamePacks { get; init; }

    /// <summary>
    /// The mod's id, which other mods' dependencies and the mod catalog know it by ("moody-lights");
    /// left out, its file or folder name without the extension
    /// </summary>
    public string? Id { get; init; }

    /// <summary>
    /// The PFWolf versions it's made for, as a range: comparisons a version must all pass
    /// (">=0.8.0 &lt;0.9.0"; also &gt;, &lt;= and =), or a version alone for it and every later
    /// one ("0.8.0"). Run on another, it still loads, with a warning. Any version when unset.
    /// </summary>
    public string? Pfwolf { get; init; }

    /// <summary>
    /// The ids of other mods it needs: it isn't loaded unless they all are too, and it loads after
    /// them, so it can change what they add. Otherwise the load order is the player's.
    /// </summary>
    public List<string>? Dependencies { get; init; }

    /// <summary>Its license, for the mod catalog: an SPDX id ("CC-BY-4.0", "MIT") or a sentence</summary>
    public string? License { get; init; }

    /// <summary>Pictures of it, for the mod catalog: PNG or JPEG files in the mod ("screenshots/hall.png")</summary>
    public List<string>? Screenshots { get; init; }
}

/// <summary>
/// A mod picked to load over pfwolf.pk3: its pk3, zip or folder, and its modinfo.yaml
/// </summary>
public class ModSource
{
    private const string ModInfoFileName = "modinfo.yaml";

    private const string GamePackInfoFileName = "gamepack-info.yaml";

    private ModSource(string fullPath, IAssetSource source, ModInfo info, GamePackInfoAsset? games)
    {
        FullPath = fullPath;
        Source = source;
        Info = info;
        Games = games;
    }

    public string FullPath { get; }
    public IAssetSource Source { get; }
    public ModInfo Info { get; }

    /// <summary>
    /// The games the mod adds, from the gamepack-info.yaml at its root (a standalone game is one
    /// with base-pack: standalone), or null when it adds none
    /// </summary>
    public GamePackInfoAsset? Games { get; }

    /// <summary>Whether the mod adds a game of its own</summary>
    public bool HasGames => Games is { GamePacks.Count: > 0 };

    /// <summary>The game packs the mod loads in: modinfo's game-packs, else the games it adds, else null (any)</summary>
    public IReadOnlyCollection<string>? ForGamePacks
        => Info.GamePacks is { Count: > 0 } ? Info.GamePacks : HasGames ? Games!.GamePacks.Keys : null;

    /// <summary>modinfo.yaml's name, or else the file or folder name</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Info.Name) ? Source.Name : Info.Name;

    /// <summary>modinfo.yaml's id, or else the file or folder name without the extension</summary>
    public string Id => string.IsNullOrWhiteSpace(Info.Id)
        ? Path.GetFileNameWithoutExtension(FullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        : Info.Id.Trim();

    /// <summary>
    /// A warning when modinfo.yaml's pfwolf range leaves out <paramref name="engineVersion"/> (or
    /// can't be read), or null: the mod loads either way
    /// </summary>
    public string? EngineVersionWarning(Version engineVersion)
    {
        if (string.IsNullOrWhiteSpace(Info.Pfwolf))
            return null;
        if (!VersionRange.TryParse(Info.Pfwolf, out var range))
            return $"Mod '{DisplayName}': its pfwolf range \"{Info.Pfwolf}\" can't be read (as \">=0.8.0 <0.9.0\", or \"0.8.0\" for it and later); loading it anyway";
        return range.Includes(engineVersion)
            ? null
            : $"Mod '{DisplayName}' is made for PFWolf {Info.Pfwolf}, not {VersionRange.Format(engineVersion)}; loading it anyway, but it may not work";
    }

    /// <summary>
    /// The mods whose dependencies are all among them, in their order. One that needs a mod that
    /// isn't there is left out (with a warning), and so, in turn, is one that needs that one.
    /// Without <paramref name="leaveOut"/> (the editor, where a mod is opened to be worked on
    /// without what it needs) each is only warned about, and they're all kept. Two mods with one
    /// id are warned about too: either would do for a mod that needs it.
    /// </summary>
    public static List<ModSource> WithDependenciesMet(IReadOnlyList<ModSource> mods, List<string> warnings, bool leaveOut = true)
    {
        foreach (var same in mods.GroupBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1))
            warnings.Add($"Mods {Listed(same.Select(mod => $"'{mod.DisplayName}'").ToList())} all have the id '{same.Key}', so a mod that needs it can't tell them apart");

        var kept = mods.ToList();
        while (true)
        {
            var ids = kept.Select(mod => mod.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            List<string> Missing(ModSource mod) =>
                (mod.Info.Dependencies ?? []).Select(id => id.Trim()).Where(id => !ids.Contains(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (!leaveOut)
            {
                foreach (var mod in kept)
                    if (Missing(mod) is { Count: > 0 } absent)
                        warnings.Add($"Mod '{mod.DisplayName}' needs {Needed(absent)}");
                return kept;
            }

            var unmet = kept.FirstOrDefault(mod => Missing(mod).Count > 0);
            if (unmet == null)
                return kept;
            warnings.Add($"Mod '{unmet.DisplayName}' needs {Needed(Missing(unmet))}, so it isn't loaded either");
            kept.Remove(unmet);
        }
    }

    /// <summary>
    /// The mods in the order they load: as given, but each after the ones it depends on, and the
    /// one the running game comes from (with what it depends on) before the rest, as they're laid
    /// over it. Mods that need each other stay as given, with a warning.
    /// </summary>
    /// <param name="gameReleaseId">The running game, which one of the mods may add</param>
    public static List<ModSource> InLoadOrder(IReadOnlyList<ModSource> mods, string gameReleaseId, List<string> warnings)
    {
        List<ModSource> Needs(ModSource mod)
        {
            var ids = (mod.Info.Dependencies ?? []).Select(id => id.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return mods.Where(other => other != mod && ids.Contains(other.Id)).ToList();
        }

        // Everything each needs, and what that needs in turn
        var allNeeds = mods.ToDictionary(mod => mod, mod =>
        {
            var found = new HashSet<ModSource>();
            var next = new Stack<ModSource>(Needs(mod));
            while (next.TryPop(out var need))
                if (found.Add(need))
                    foreach (var further in Needs(need))
                        next.Push(further);
            return found;
        });
        bool NeedEachOther(ModSource a, ModSource b) => allNeeds[a].Contains(b) && allNeeds[b].Contains(a);

        var told = new HashSet<ModSource>();
        foreach (var mod in mods.Where(mod => allNeeds[mod].Contains(mod) && !told.Contains(mod)))
        {
            var circle = mods.Where(other => other == mod || NeedEachOther(mod, other)).ToList();
            told.UnionWith(circle);
            warnings.Add($"Mods {Listed(circle.Select(one => $"'{one.DisplayName}'").ToList())} need each other, so they load in the order they're listed");
        }

        var ordered = new List<ModSource>();
        void Add(ModSource mod)
        {
            if (ordered.Contains(mod))
                return;
            foreach (var need in mods.Where(other => allNeeds[mod].Contains(other) && !NeedEachOther(mod, other)))
                Add(need);
            ordered.Add(mod);
        }

        foreach (var mod in mods.OrderBy(mod => mod.Games?.GamePacks.ContainsKey(gameReleaseId) == true ? 0 : 1))
            Add(mod);
        return ordered;
    }

    // 'a', which isn't loaded; 'a' and 'b', which aren't loaded
    private static string Needed(List<string> ids)
    {
        var quoted = ids.Select(id => $"'{id}'").ToList();
        return quoted.Count == 1 ? $"{quoted[0]}, which isn't loaded" : $"{Listed(quoted)}, which aren't loaded";
    }

    // a; a and b; a, b and c
    private static string Listed(List<string> items) =>
        items.Count == 1 ? items[0] : $"{string.Join(", ", items[..^1])} and {items[^1]}";

    /// <summary>The mods/ folder beside the exe (in a macOS app, in its Contents/Resources: GameInstall)</summary>
    public static string ModsFolder => Path.Combine(GameInstall.Folder, "mods");

    /// <summary>Where mods are looked for, in order: beside the exe, then the player's data folder's (UserDataFolder)</summary>
    public static IReadOnlyList<string> ModsFolders =>
        Path.GetFullPath(ModsFolder).Equals(Path.GetFullPath(UserDataFolder.ModsFolder), StringComparison.OrdinalIgnoreCase)
            ? [ModsFolder]
            : [ModsFolder, UserDataFolder.ModsFolder];

    /// <summary>
    /// Where a new mod goes (--make-mod's): the mods folder beside the exe when it can be written
    /// to (or made) and isn't inside a macOS app, else the player's data folder's, made when it
    /// isn't there
    /// </summary>
    public static string WritableModsFolder => WritableModsFolderOf(GameInstall.Folder);

    /// <summary>The same for a game in another folder (the editor's game folder)</summary>
    public static string WritableModsFolderOf(string gameFolder)
    {
        var mods = Path.Combine(gameFolder, "mods");
        // (Writing inside a macOS app would break its signature)
        if (!GameInstall.IsInsideApp(gameFolder) && CanWriteTo(mods))
            return mods;
        try
        {
            Directory.CreateDirectory(UserDataFolder.ModsFolder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Said when the mod is written there
        }
        return UserDataFolder.ModsFolder;
    }

    // Whether a file can be made in the folder, or, when it isn't there yet, in the folder it'd be
    // made in; nothing is left behind
    private static bool CanWriteTo(string folder)
    {
        var existing = Directory.Exists(folder) ? folder : Path.GetDirectoryName(Path.GetFullPath(folder));
        if (existing == null || !Directory.Exists(existing))
            return false;
        try
        {
            var probe = Path.Combine(existing, $".pfwolf-write-test-{Guid.NewGuid():N}");
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// The full path of a mod named on the command line, when it's there as given. Called before
    /// the working folder can change, since a relative path means the folder the game started in.
    /// Anything else is kept as it is, to be looked for in mods/.
    /// </summary>
    public static string FullPathIfExists(string path)
        => File.Exists(path) || Directory.Exists(path) ? Path.GetFullPath(path) : path;

    /// <summary>
    /// Where a named mod is: as given, then in each of the mods folders, as named and with .pk3
    /// added (so "--file mymod" finds mods/mymod.pk3). Null when it's in none of them.
    /// </summary>
    public static string? ResolvePath(string path)
    {
        var candidates = new List<string> { path };
        if (!Path.IsPathRooted(path))
        {
            foreach (var folder in ModsFolders)
            {
                candidates.Add(Path.Combine(folder, path));
                candidates.Add(Path.Combine(folder, path + ".pk3"));
            }
        }

        var found = candidates.FirstOrDefault(candidate => File.Exists(candidate) || Directory.Exists(candidate));
        return found == null ? null : Path.GetFullPath(found);
    }

    /// <summary>
    /// Whether the mod can load in this game pack: its modinfo.yaml names it or a pack it's built
    /// on (see GamePackList.Includes), or names none. A mod that adds games loads only in them
    /// (unless its modinfo says otherwise): a standalone game's files would make a mess of another's.
    /// </summary>
    public bool IsForGamePack(string gamePackId, IReadOnlyList<string> basePackIds)
        => GamePackList.Includes(ForGamePacks, gamePackId, basePackIds);

    /// <summary>
    /// Every pk3, zip and folder in the mods folders, by name. One of the same name in both is the
    /// game folder's, as ResolvePath finds it.
    /// </summary>
    public static IEnumerable<string> FindInModsFolder()
        => ModsFolders
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateDirectories(folder)
                .Concat(Directory.EnumerateFiles(folder).Where(file =>
                    Path.GetExtension(file).Equals(".pk3", StringComparison.OrdinalIgnoreCase)
                    || Path.GetExtension(file).Equals(".zip", StringComparison.OrdinalIgnoreCase))))
            .DistinctBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// Opens a mod, or gives null (with the reason in warnings) when it can't be read
    /// </summary>
    public static ModSource? TryOpen(string fullPath, List<string> warnings)
    {
        IAssetSource source;
        try
        {
            source = Directory.Exists(fullPath) ? new DirectoryAssetSource(fullPath) : new Pk3AssetSource(fullPath);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            warnings.Add($"Mod '{fullPath}' can't be read, so it isn't loaded: {e.Message}");
            return null;
        }

        var info = new ModInfo();
        var infoPath = source.EntryPaths.FirstOrDefault(path => path.Equals(ModInfoFileName, StringComparison.OrdinalIgnoreCase));
        if (infoPath != null)
        {
            try
            {
                info = YamlDataEntryLoader.Read<ModInfo>(source.Open(infoPath));
            }
            catch (Exception e)
            {
                warnings.Add($"Mod '{source.Name}': {ModInfoFileName} can't be read ({e.Message}); loading it without");
            }
        }

        return new ModSource(fullPath, source, info, ReadGames(source, warnings));
    }

    /// <summary>
    /// The games a mod's root gamepack-info.yaml adds, or null when it has none or it can't be
    /// read. A folder mod's games look for their data files in the folder first (ModFolder).
    /// </summary>
    public static GamePackInfoAsset? ReadGames(IAssetSource source, List<string> warnings)
    {
        var modFolder = (source as DirectoryAssetSource)?.RootPath;
        var path = source.EntryPaths.FirstOrDefault(entry => entry.Equals(GamePackInfoFileName, StringComparison.OrdinalIgnoreCase));
        if (path == null)
            return null;

        try
        {
            var games = YamlDataEntryLoader.Read<Dictionary<string, GamePack>>(source.Open(path)) ?? [];
            if (modFolder != null)
                games = games.ToDictionary(game => game.Key, game => game.Value with { ModFolder = modFolder });
            return new GamePackInfoAsset(games);
        }
        catch (Exception e)
        {
            warnings.Add($"Mod '{source.Name}': {GamePackInfoFileName} can't be read ({e.Message}); it adds no games");
            return null;
        }
    }

    /// <summary>
    /// Opens the mods named on the command line that add games, quietly leaving out any that
    /// can't be opened (loading them later says why)
    /// </summary>
    public static List<ModSource> OpenGameMods(IEnumerable<string> modPaths)
    {
        var mods = new List<ModSource>();
        foreach (var modPath in modPaths.Where(path => !string.IsNullOrWhiteSpace(path)))
        {
            if (ResolvePath(modPath) is { } fullPath && TryOpen(fullPath, []) is { HasGames: true } mod)
                mods.Add(mod);
        }
        return mods;
    }
}
