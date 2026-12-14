using PFWolf.Loaders;

namespace PFWolf.Assets;

/// <summary>
/// A game-packs list, as menudefs and mods give it: which packs something belongs in
/// </summary>
public static class GamePackList
{
    /// <summary>
    /// Whether a game-packs list takes in the running pack: when the list is empty or unset, when
    /// it names the pack, or when it names one of the packs it's built on (its base-pack, that
    /// one's base-pack, and so on). The nearest of those the list names decides, and "!pack"
    /// leaves one out: [wolf3d] is for Wolf3D and every pack built on it, [wolf3d, "!spear"] is
    /// for them apart from Spear and the packs built on Spear, and [wolf3d, "!spear", spear-demo]
    /// takes Spear's demo back in. "*" takes in every pack the list doesn't otherwise decide:
    /// ["*", "!wolf3d-shareware"] is for every game but the shareware, standalone ones too.
    /// </summary>
    /// <param name="basePackIds">The packs the running one is built on, nearest first</param>
    public static bool Includes(IReadOnlyCollection<string>? gamePacks, string gamePackId, IReadOnlyList<string> basePackIds)
    {
        if (gamePacks == null || gamePacks.Count == 0)
            return true;

        foreach (var pack in basePackIds.Prepend(gamePackId))
        {
            if (gamePacks.Contains(pack, StringComparer.OrdinalIgnoreCase))
                return true;
            if (gamePacks.Contains("!" + pack, StringComparer.OrdinalIgnoreCase))
                return false;
        }

        return gamePacks.Contains(AnyPack);
    }

    /// <summary>The game-packs entry for every pack</summary>
    public const string AnyPack = "*";

    /// <summary>A list entry's pack name, without the "!" that leaves a pack out</summary>
    public static string PackName(string entry) => entry.TrimStart('!');
}

public record GamePackInfoAsset : Asset
{
    public GamePackInfoAsset(Dictionary<string, GamePack> gamePacks)
    {
        GamePacks = gamePacks;
    }

    public Dictionary<string, GamePack> GamePacks { get; init; } = [];

    /// <summary>
    /// This list with the games mods give in their own gamepack-info.yaml added. A mod can only
    /// add games: one already listed is left as it is (with a warning).
    /// </summary>
    public GamePackInfoAsset WithModGames(IEnumerable<(string ModName, GamePackInfoAsset Info)> modGames, Action<string>? warn = null)
    {
        var gamePacks = new Dictionary<string, GamePack>(GamePacks, StringComparer.OrdinalIgnoreCase);
        foreach (var (modName, info) in modGames)
        {
            foreach (var (id, gamePack) in info.GamePacks)
            {
                if (!gamePacks.TryAdd(id, gamePack))
                    warn?.Invoke($"Mod '{modName}': gamepack-info.yaml gives a game '{id}' there already is, so it's left out");
            }
        }
        return new GamePackInfoAsset(gamePacks);
    }

    /// <summary>
    /// Palette asset name (game-palette) of a game release entry, e.g. "wolf3d-apogee" -> "wolfpal":
    /// its own, else the nearest of its base packs' (a standalone game's is standalone's)
    /// </summary>
    public string GetGamePalette(string releaseId)
    {
        var palette = WithBasePacks(releaseId).Select(gamePack => gamePack.GamePalette).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));
        if (string.IsNullOrWhiteSpace(palette))
            throw new KeyNotFoundException($"'{releaseId}' in gamepacks/gamepack-info.yaml has no game-palette");

        return palette;
    }

    /// <summary>
    /// The data files a release plays from: its own file-pack, else the nearest of its base packs'
    /// (a mod's game built on wolf3d plays wolf3d's files). Null when none has one, as for a
    /// standalone game, which has every asset in its pk3s.
    /// </summary>
    public FilePack? GetFilePack(string releaseId) => FilePackOwner(releaseId)?.FilePack;

    // The pack whose file-pack the release plays from: its own, else the nearest base pack's
    private GamePack? FilePackOwner(string releaseId)
        => WithBasePacks(releaseId).FirstOrDefault(gamePack => gamePack.FilePack != null);

    /// <summary>
    /// The folder of the mod whose game gives the release's file-pack, where its data files are
    /// looked for first; null when the file-pack is pfwolf.pk3's (or a pk3 mod's)
    /// </summary>
    public string? GetDataFolder(string releaseId) => FilePackOwner(releaseId)?.ModFolder;

    /// <summary>
    /// Where one of the release's data files is: in the folder of the mod whose game gives the
    /// file-pack when it's there (a raw data mod's VSWAP.WL6), else the name as given, which is
    /// the game folder's (the working folder), else the player's data folder's (UserDataFolder),
    /// else the name as given. Each with the name's case as it is on disk (VSWAP.WL6 for
    /// vswap.wl6), for file systems that care.
    /// </summary>
    public string ResolveDataFile(string releaseId, string file)
    {
        if (GetDataFolder(releaseId) is { } folder && CaseInsensitiveFile.Find(Path.Combine(folder, file)) is var inMod && File.Exists(inMod))
            return inMod;
        return UserDataFolder.FindBesideGame(file);
    }

    /// <summary>Whether a release plays from data files in the game folder (one built on standalone doesn't)</summary>
    public bool HasDataFiles(string releaseId) => GetFilePack(releaseId) != null;

    // The release's entry, then its base packs' that gamepack-info lists, nearest first
    private IEnumerable<GamePack> WithBasePacks(string releaseId)
    {
        yield return GetGamePack(releaseId);
        foreach (var basePack in GetBasePackChain(releaseId))
        {
            if (FindBasePack(basePack) is { } gamePack)
                yield return gamePack;
        }
    }

    /// <summary>
    /// A base-pack's entry: the one of its name, else the release of one of PFWolf's own packs of
    /// that name, so a mod's game can be built on any
    /// pack by its folder name
    /// </summary>
    private GamePack? FindBasePack(string basePack)
        => TryGetEntry(basePack, out var gamePack) ? gamePack
            : PFWolf.Managers.GameTypes.ReleaseIdOfPack(basePack) is { } release && GamePacks.TryGetValue(release, out gamePack) ? gamePack
            : null;

    /// <summary>
    /// A release's entry by its key, or by the key it had before (blake-aog for blake: see
    /// GameTypes.CurrentReleaseId)
    /// </summary>
    public bool TryGetEntry(string releaseId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out GamePack? gamePack)
        => GamePacks.TryGetValue(releaseId, out gamePack)
           || GamePacks.TryGetValue(PFWolf.Managers.GameTypes.CurrentReleaseId(releaseId), out gamePack);

    // A base-pack or menus-like as gamepack-info.yaml names the pack now (blake for blake-aog)
    private static string? CurrentId(string? id) => id == null ? null : PFWolf.Managers.GameTypes.CurrentReleaseId(id);

    /// <summary>
    /// A data file a release's file-pack gives one of its kinds of files,
    /// e.g. ("wolf3d-apogee", "audio", d => d.Data) -> "audiot.wl6"
    /// </summary>
    public string GetDataFile(string releaseId, string kind, Func<FileLoaderDetails, FileReference?> selectFile)
    {
        var file = selectFile(GetFileLoader(releaseId, kind))?.File;
        if (string.IsNullOrWhiteSpace(file))
            throw new KeyNotFoundException($"'{releaseId}' in gamepacks/gamepack-info.yaml is missing a file name for its {kind} files");

        return ResolveDataFile(releaseId, file);
    }

    /// <summary>A release's file-pack files of one kind (audio, maps, graphics, vswap), or null when it has none</summary>
    public FileLoaderDetails? FindFileLoader(string releaseId, string kind) => GetFilePack(releaseId)?.Files(kind);

    /// <summary>A release's file-pack files of one kind (audio, maps, graphics, vswap)</summary>
    public FileLoaderDetails GetFileLoader(string releaseId, string kind)
        => FindFileLoader(releaseId, kind)
           ?? throw new KeyNotFoundException($"'{releaseId}' in gamepacks/gamepack-info.yaml has no {kind}: in its file-pack");

    /// <summary>
    /// The release's data files that aren't in the game folder, its movies apart (it can go
    /// without them) and the levels' pair too (a pk3 can have the levels)
    /// </summary>
    public List<string> FindMissingDataFiles(string releaseId)
        => DataFiles(releaseId, includeMaps: false)
            .Select(file => file.File!)
            .Where(file => !File.Exists(ResolveDataFile(releaseId, file)))
            .ToList();

    /// <summary>
    /// The release's data files in the game folder whose md5 isn't the one gamepack-info gives:
    /// another version of the game's files
    /// </summary>
    public List<string> FindMismatchedDataFiles(string releaseId)
        => DataFiles(releaseId, includeMaps: true)
            .Select(file => (Path: ResolveDataFile(releaseId, file.File!), file.Md5))
            .Where(file => !string.IsNullOrWhiteSpace(file.Md5) && File.Exists(file.Path))
            .Where(file => !Md5Of(file.Path).Equals(file.Md5!.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(file => file.Path)
            .ToList();

    /// <summary>
    /// Whether two releases' data files have the same names, so only their md5s tell them apart
    /// (wolf3d's GT files and wolf3d-apogee's)
    /// </summary>
    public bool HasSameDataFileNames(string releaseId, string otherReleaseId)
    {
        static HashSet<string> Names(IEnumerable<FileReference> files)
            => files.Select(file => file.File!.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return Names(DataFiles(releaseId, includeMaps: true)).SetEquals(Names(DataFiles(otherReleaseId, includeMaps: true)));
    }

    private IEnumerable<FileReference> DataFiles(string releaseId, bool includeMaps)
        => (GetFilePack(releaseId)?.AllFiles ?? [])
            .Where(files => includeMaps || files.Kind != FilePack.MapsKind)
            .SelectMany(files => new[] { files.Files.Header, files.Files.Data, files.Files.Dict })
            .Where(file => !string.IsNullOrWhiteSpace(file?.File))
            .Select(file => file!);

    /// <summary>A file's md5 as gamepack-info writes it (upper-case hex)</summary>
    public static string Md5Of(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(System.Security.Cryptography.MD5.HashData(stream));
    }

    /// <summary>
    /// The packs a release is built on, nearest first: its base-pack, then that pack's base-pack
    /// (the release of the pack's name gives it), and so on (spear-demo -> [spear, wolf3d])
    /// </summary>
    public List<string> GetBasePackChain(string releaseId)
    {
        var chain = new List<string>();
        releaseId = PFWolf.Managers.GameTypes.CurrentReleaseId(releaseId);
        var basePack = CurrentId(TryGetEntry(releaseId, out var gamePack) ? gamePack.BasePack : null);
        while (!string.IsNullOrWhiteSpace(basePack)
               && !basePack.Equals(releaseId, StringComparison.OrdinalIgnoreCase)
               && !chain.Contains(basePack, StringComparer.OrdinalIgnoreCase))
        {
            chain.Add(basePack);
            basePack = CurrentId(FindBasePack(basePack)?.BasePack);
        }

        return chain;
    }

    /// <summary>
    /// The packs a release's menus answer to in menudefs game-packs lists, after its own: its base
    /// packs, then the one it gives as menus-like
    /// </summary>
    public List<string> GetMenuPackChain(string releaseId)
    {
        var chain = GetBasePackChain(releaseId);
        var like = CurrentId(TryGetEntry(releaseId, out var gamePack) ? gamePack.MenusLike : null);
        if (!string.IsNullOrWhiteSpace(like) && !like.Equals(releaseId, StringComparison.OrdinalIgnoreCase)
            && !chain.Contains(like, StringComparer.OrdinalIgnoreCase))
            chain.Add(like);
        return chain;
    }

    public GamePack GetGamePack(string releaseId)
        => TryGetEntry(releaseId, out var gamePack)
            ? gamePack
            : throw new KeyNotFoundException($"No '{releaseId}' entry in gamepacks/gamepack-info.yaml");
}

/// <summary>
/// A data file in the game folder: { file: audiohed.wl6, md5: ... }, or its name alone when it
/// needs no md5 (IntroMovie: ianim.bs6)
/// </summary>
public record FileReference
{
    /// <summary>The file's name (audiohed.wl6)</summary>
    public string? File { get; init; }

    /// <summary>
    /// The file's md5, telling this release's files from another version's with the same names
    /// (wolf3d's and wolf3d-apogee's); a file that doesn't match is another version, refused
    /// with strict-md5
    /// </summary>
    public string? Md5 { get; init; }
}

/// <summary>
/// One kind of a release's data files. Which it has depends on the kind: audio and maps a header
/// and data (audiohed and audiot, maphead and gamemaps), graphics a dict, header and data
/// (vgadict, vgahead, vgagraph), and vswap data.
/// </summary>
public record FileLoaderDetails
{
    /// <summary>The header file: where each chunk is in the data file</summary>
    public FileReference? Header { get; init; }

    /// <summary>The data file itself</summary>
    public FileReference? Data { get; init; }

    /// <summary>The graphics' dictionary file (vgadict), its pictures' compression table</summary>
    public FileReference? Dict { get; init; }

    /// <summary>
    /// "font-count": the graphics' number of font chunks after STRUCTPIC, which the file itself
    /// doesn't record (2 when left out, as in Wolf3D and Spear; Blake Stone has 5)
    /// </summary>
    public int? FontCount { get; init; }
}

/// <summary>
/// A release's data files, the ones the game folder has to hold to play it. Before 0.9.5 the
/// kinds were under file-loaders:, by their loaders' names (Wolf3DAudioFileLoader: for audio:,
/// JamMovieFileLoader: { movies: } for movies:), which is still read.
/// </summary>
public record FilePack
{
    /// <summary>
    /// The release's files, as the game names them ("Wolfenstein 3D v1.4 (Apogee)"): in place of
    /// the title when it says what's running, and when its files aren't there
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// "strict-md5": data files whose md5 isn't the one given are refused, for a release whose
    /// other versions are laid out differently (the shareware: v1.0-1.2 aren't v1.4's layout)
    /// </summary>
    public bool StrictMd5 { get; init; }

    /// <summary>The sounds and music: header (audiohed) and data (audiot)</summary>
    public FileLoaderDetails? Audio { get; init; }

    /// <summary>The levels: header (maphead) and data (gamemaps, or Blake Stone's maptemp)</summary>
    public FileLoaderDetails? Maps { get; init; }

    /// <summary>The pictures and fonts: dict (vgadict), header (vgahead), data (vgagraph) and font-count</summary>
    public FileLoaderDetails? Graphics { get; init; }

    /// <summary>The walls, sprites and digitized sounds: data (vswap)</summary>
    public FileLoaderDetails? Vswap { get; init; }

    /// <summary>
    /// Blake Stone's JAM movies, by the name game-info and movies.yaml play them by
    /// (IntroMovie: ianim.bs6). The game goes without one that's missing.
    /// </summary>
    public Dictionary<string, FileReference>? Movies { get; init; }

    /// <summary>The kinds' keys: audio, maps, graphics, vswap</summary>
    public const string AudioKind = "audio", MapsKind = "maps", GraphicsKind = "graphics", VswapKind = "vswap";

    /// <summary>
    /// One kind of files by its key (audio) or by the loader's name gamepack-info gave it before
    /// (Wolf3DAudioFileLoader); null when the release has none
    /// </summary>
    public FileLoaderDetails? Files(string kind) => GamePackInfoFormerKeys.FileKind(kind) switch
    {
        AudioKind => Audio,
        MapsKind => Maps,
        GraphicsKind => Graphics,
        VswapKind => Vswap,
        _ => null,
    };

    /// <summary>Every kind of files the release gives, by its key</summary>
    [YamlDotNet.Serialization.YamlIgnore]
    public IEnumerable<(string Kind, FileLoaderDetails Files)> AllFiles
    {
        get
        {
            if (Audio != null) yield return (AudioKind, Audio);
            if (Maps != null) yield return (MapsKind, Maps);
            if (Graphics != null) yield return (GraphicsKind, Graphics);
            if (Vswap != null) yield return (VswapKind, Vswap);
        }
    }
}

public record GamePack
{
    /// <summary>The game's name ("Spear of Destiny")</summary>
    public string? Title { get; init; }

    /// <summary>
    /// "game-palette": the palette the game is drawn in (palettes/NAME.pal: wolfpal); left out,
    /// the nearest base pack's
    /// </summary>
    public string? GamePalette { get; init; }

    /// <summary>
    /// "base-pack": game pack whose actordefs/mapdefs/gamepacks files this one starts from,
    /// overriding them with its own; that pack's own base-pack comes before it, and so on.
    /// (Every file in mapdefs/{pack}/ is loaded; there's no list.) A stand-alone game is built
    /// on standalone, which has no data files.
    /// </summary>
    public string? BasePack { get; init; }

    /// <summary>
    /// "menus-like": a pack whose menudefs game-packs entries this one's menus take as their own
    /// (that pack alone, not its base packs), without starting from its files: a standalone game
    /// that wants the Apogee release's "Read This!" names wolf3d-apogee
    /// </summary>
    public string? MenusLike { get; init; }

    /// <summary>
    /// "file-pack": the data files the release plays from; left out, the nearest base pack's, and
    /// with none along the way, none at all (everything comes from the pk3s)
    /// </summary>
    public FilePack? FilePack { get; init; }

    /// <summary>
    /// The folder of the mod that adds this game, where its file-pack's data files are looked for
    /// before the game folder (a raw data mod); null for pfwolf.pk3's games and a pk3 mod's. Not
    /// read from the YAML: ModSource sets it.
    /// </summary>
    [YamlDotNet.Serialization.YamlIgnore]
    public string? ModFolder { get; init; }
}
