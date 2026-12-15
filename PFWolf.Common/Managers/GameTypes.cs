using System.ComponentModel;
using System.Reflection;
using PFWolf.Assets;
using PFWolf.Loaders;

namespace PFWolf.Managers;

public enum GameType
{
    [Description("wolf3d")]
    Wolf3D,
    [Description("spear")]
    SpearOfDestiny,
    [Description("blake")]
    BlakeStone,
    [Description("planetstrike")]
    PlanetStrike,
    [Description("wolf3d-shareware")]
    WolfShareware,
    [Description("wolf3d-apogee")]
    WolfApogee,
    [Description("spear-demo")]
    SpearDemo,
    [Description("blake-shareware")]
    BlakeShareware,
    [Description("blake-v1")]
    BlakeV1,
    [Description("blake-v2")]
    BlakeV2
}

/// <summary>
/// The game that runs: its pack ("wolf3d", the gamepacks/ folder name menudefs and mods list) and
/// release (its key in gamepack-info.yaml, which is the same id). Type is null for a game a mod adds,
/// whose pack and release are both its key in the mod's gamepack-info.yaml, and ModPath that mod's
/// full path (so the game can be started again with it).
/// </summary>
public sealed record GameSelection(string PackId, string ReleaseId, GameType? Type, string? ModPath = null)
{
    public static GameSelection Of(GameType type) => new(GameTypes.GetGamePackId(type), GameTypes.GetReleaseId(type), type);

    /// <summary>A game a mod adds</summary>
    public static GameSelection ModGame(string id, string modPath) => new(id, id, null, modPath);
}

/// <summary>
/// The games PFWolf runs, and which one the data files in the game folder are for
/// </summary>
public static class GameTypes
{
    /// <summary>
    /// The game to run: one --game names that a mod on the command line adds (a standalone
    /// game), else one of PFWolf's own (see PickGameType). With no --game, a mod that adds a game
    /// runs the first game it adds, so a standalone mod dropped on the exe plays.
    /// </summary>
    /// <param name="requestedPack">--game's pack id, or empty</param>
    /// <param name="modPaths">The command line's mods (paths, or names in the mods folder)</param>
    public static GameSelection PickGame(string? requestedPack, IEnumerable<string> modPaths)
    {
        var modGames = ModSource.OpenGameMods(modPaths)
            .SelectMany(mod => mod.Games!.GamePacks.Keys.Select(id => (Id: id, Mod: mod)))
            .Where(game => !KnownGamePackIds.Concat(FormerReleaseIdNames)
                .Contains(game.Id, StringComparer.OrdinalIgnoreCase))
            .ToList();

        var requested = requestedPack?.Trim();
        if (!string.IsNullOrEmpty(requested))
        {
            var modGame = modGames.FirstOrDefault(game => game.Id.Equals(requested, StringComparison.OrdinalIgnoreCase));
            if (modGame.Id != null)
                return GameSelection.ModGame(modGame.Id, modGame.Mod.FullPath);
            return GameSelection.Of(PickGameType(ParseGameType(requested)));
        }

        if (modGames.Count > 0)
            return GameSelection.ModGame(modGames[0].Id, modGames[0].Mod.FullPath);

        return GameSelection.Of(PickGameType(null));
    }

    /// <summary>
    /// What's played when no game is asked for, or the one asked for has no data files here: the
    /// first of these whose data files are all in the game folder
    /// </summary>
    private static readonly GameType[] FallbackOrder =
        [GameType.Wolf3D, GameType.WolfShareware, GameType.SpearOfDestiny, GameType.SpearDemo, GameType.BlakeStone, GameType.BlakeShareware,
         GameType.PlanetStrike];

    /// <summary>
    /// The game to run: the one --game asks for when its data files are here, else the first game
    /// whose files are (Wolf3D's shareware first, so asking for Wolf3D with only the shareware's
    /// files plays that; asking for Spear with only its demo's plays the demo, and Blake Stone with
    /// only its shareware's plays that). With none, the one
    /// asked for (or Wolf3D), which then says what's missing.
    /// A game's files can be another release's under the same names (Apogee's Wolf3D files are
    /// named as the GT ones wolf3d is for): then that release, which strict-md5 marks, is played.
    /// </summary>
    public static GameType PickGameType(GameType? requested)
    {
        GamePackInfoAsset? gamePackInfo;
        try
        {
            gamePackInfo = PfWolfPk3Loader.ReadGamePackInfo(new Pk3AssetSource(AssetManager.BasePk3FileName));
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            gamePackInfo = null;        // loading the assets reports it
        }

        if (gamePackInfo == null)
            return requested ?? GameType.Wolf3D;

        bool IsStrict(GameType type) => gamePackInfo.GetGamePack(GetReleaseId(type)).FilePack?.StrictMd5 == true;

        bool HasDataFiles(GameType type)
            => gamePackInfo.GamePacks.ContainsKey(GetReleaseId(type))
               && gamePackInfo.FindMissingDataFiles(GetReleaseId(type)).Count == 0
               && (!IsStrict(type) || gamePackInfo.FindMismatchedDataFiles(GetReleaseId(type)).Count == 0);

        // The game the files here are for, when they're the given game's by name: the game itself,
        // unless they're another version, and a strict release with the same file names fits them
        GameType? Playable(GameType type)
        {
            if (!HasDataFiles(type))
                return null;
            if (IsStrict(type) || gamePackInfo.FindMismatchedDataFiles(GetReleaseId(type)).Count == 0)
                return type;

            foreach (var other in Enum.GetValues<GameType>())
            {
                if (other != type && gamePackInfo.GamePacks.ContainsKey(GetReleaseId(other)) && IsStrict(other)
                    && gamePackInfo.HasSameDataFileNames(GetReleaseId(type), GetReleaseId(other)) && HasDataFiles(other))
                    return other;
            }
            return type;
        }

        void NoteSwitch(GameType asked, GameType played, string reason)
        {
            if (played != asked)
                WarningLog.Write($"Running {GetGamePackId(played)}: {reason}");
        }

        string Description(GameType type)
        {
            var gamePack = gamePackInfo.GetGamePack(GetReleaseId(type));
            return gamePack.FilePack?.Description ?? gamePack.Title ?? GetGamePackId(type);
        }

        if (requested is { } asked && Playable(asked) is { } game)
        {
            NoteSwitch(asked, game, $"the data files here are {Description(game)}'s.");
            return game;
        }

        // Asked for Wolf3D (or for nothing): its shareware is the closest thing; for Spear, its
        // demo; for Blake Stone, its shareware
        var candidates = requested switch
        {
            null or GameType.Wolf3D => FallbackOrder,
            GameType.SpearOfDestiny => [GameType.SpearDemo],
            GameType.BlakeStone => [GameType.BlakeShareware],
            // Another release of Aliens of Gold: blake picks whichever one the files here are
            GameType.BlakeV1 or GameType.BlakeV2 => [GameType.BlakeStone, GameType.BlakeShareware],
            _ => [],
        };
        foreach (var type in candidates)
        {
            if (Playable(type) is not { } found)
                continue;
            NoteSwitch(requested ?? GameType.Wolf3D, found, requested == null
                ? $"its data files are the ones here ({Description(found)}; --game picks another)."
                : $"{GetGamePackId(requested.Value)}'s data files aren't here.");
            return found;
        }

        return requested ?? GameType.Wolf3D;
    }

    /// <summary>
    /// The game --game names by its pack id ("spear"); null when unset or unknown
    /// </summary>
    public static GameType? ParseGameType(string gamePackId)
    {
        if (string.IsNullOrWhiteSpace(gamePackId))
            return null;

        foreach (var type in Enum.GetValues<GameType>())
        {
            if (GetGamePackId(type).Equals(gamePackId.Trim(), StringComparison.OrdinalIgnoreCase))
                return type;
        }

        WarningLog.Write($"Unknown --game '{gamePackId}' (expected {string.Join(", ", KnownGamePackIds)}); picking by the data files here.");
        return null;
    }

    /// <summary>
    /// Key of a game's release in gamepacks/gamepack-info.yaml, which names its data files and
    /// palette: its pack id ("wolf3d-apogee"), as for a game a mod adds
    /// </summary>
    public static string GetReleaseId(GameType type) => GetGamePackId(type);

    /// <summary>
    /// The release keys Blake Stone's and Planet Strike's entries had before they were named by
    /// their packs (after 0.9.5), still taken where a release or base pack is named: a mod's base-pack
    /// or menus-like, --make-mod's --base
    /// </summary>
    private static readonly Dictionary<string, string> FormerReleaseIds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["blake-aog"] = "blake",
        ["blake-ps"] = "planetstrike",
    };

    /// <summary>A release or pack id as gamepack-info.yaml names it now ("blake-aog" -> "blake")</summary>
    public static string CurrentReleaseId(string id)
        => FormerReleaseIds.TryGetValue(id.Trim(), out var current) ? current : id;

    /// <summary>The ids gamepack-info.yaml no longer uses but still takes ("blake-aog", "blake-ps")</summary>
    public static IEnumerable<string> FormerReleaseIdNames => FormerReleaseIds.Keys;

    /// <summary>
    /// The game's own folder under %APPDATA%\PFWolf, for its settings, saves and recorded demos
    /// ("Wolfenstein3D"); a game a mod adds goes by its pack id
    /// </summary>
    public static string UserFolderName(GameSelection game) => game.Type switch
    {
        null => SafeFolderName(game.PackId),
        GameType.SpearOfDestiny => "SpearOfDestiny",
        GameType.BlakeStone or GameType.BlakeV1 or GameType.BlakeV2 => "BlakeStone",     // the same game's other releases
        GameType.PlanetStrike => "PlanetStrike",
        GameType.WolfShareware => "Wolfenstein3DShareware",
        GameType.SpearDemo => "SpearOfDestinyDemo",
        GameType.BlakeShareware => "BlakeStoneShareware",
        _ => "Wolfenstein3D",       // Apogee's release too: the same game, so the same settings
    };

    /// <summary>Where the game records demos (DEMO0.dmo...) unless --demodir says otherwise</summary>
    public static string DemosFolder(GameSelection game)
        => Path.Combine(UserSettingsFolder.Path, UserFolderName(game), "demos");

    private static string SafeFolderName(string name)
    {
        var safe = PortableFileName.Clean(name).Trim('.', ' ');
        return safe.Length == 0 ? "Game" : safe;
    }

    /// <summary>
    /// The release key in gamepack-info.yaml of one of PFWolf's own game packs (the pack's own
    /// id, "blake-aog" taken for "blake"), or null for a pack it doesn't know
    /// </summary>
    public static string? ReleaseIdOfPack(string gamePackId)
    {
        var id = CurrentReleaseId(gamePackId.Trim());
        return Enum.GetValues<GameType>()
            .Where(type => GetGamePackId(type).Equals(id, StringComparison.OrdinalIgnoreCase))
            .Select(type => GetReleaseId(type))
            .FirstOrDefault();
    }

    /// <summary>
    /// Every game pack name the engine knows about
    /// </summary>
    public static IEnumerable<string> KnownGamePackIds => Enum.GetValues<GameType>().Select(GetGamePackId);

    /// <summary>
    /// Name of a game's pack ("wolf3d", "spear"): the gamepacks/ folder name, and what menudefs
    /// list under game-packs
    /// </summary>
    public static string GetGamePackId(GameType type)
        => typeof(GameType).GetField(type.ToString())?.GetCustomAttribute<DescriptionAttribute>()?.Description
           ?? type.ToString().ToLowerInvariant();
}
