using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Loaders;
using PFWolf.Loaders.Uwmf;

namespace PFWolf.Editor.Editing;

/// <summary>One plane of the file going onto one plane of the level</summary>
public readonly record struct PlaneImport(int From, int To);

/// <summary>
/// What to import: which of the file's levels, which planes onto which, and where: the level
/// being edited, or a new one named <see cref="NewLevelName"/>
/// </summary>
public sealed record ImportRequest(WdcMap Source, IReadOnlyList<PlaneImport> Planes, string? NewLevelName);

/// <summary>A file to import: its levels as planes, and what they were read from when it's a UWMF level</summary>
public sealed record ImportFile(IReadOnlyList<WdcMap> Maps, UwmfMap? Uwmf = null);

/// <summary>
/// Planes from a WDC map file (.map), or an ECWolf map (a .wad, binary or UWMF, or a .uwmf), into
/// a level. A UWMF level is turned into planes through the mapdefs of the level it goes onto, so
/// what it needs of its own gets codes that level doesn't use.
/// </summary>
public static class MapImport
{
    /// <summary>The levels in the file, through the game's mapdefs, or why it can't be read</summary>
    public static ImportFile ReadFile(string path, MapObjectTranslationAsset mapdefs)
    {
        var data = File.ReadAllBytes(path);
        var textmap = Path.GetExtension(path).Equals(".uwmf", StringComparison.OrdinalIgnoreCase) ? data : TextmapOf(data);
        if (textmap == null)
            return new ImportFile(WdcMapFile.ReadFile(data));

        var uwmf = EcWolfMapLoader.LoadUwmf(textmap).Uwmf!;
        var level = UwmfTranslator.ToMapAsset(uwmf, mapdefs);
        return new ImportFile([new WdcMap(level.Name, level.Width, level.Height, level.MapData)], uwmf);
    }

    // A WAD's UWMF text, or null for a binary map or a file that isn't a WAD
    private static byte[]? TextmapOf(byte[] data)
    {
        if (data.Length < 4 || System.Text.Encoding.ASCII.GetString(data, 0, 4) is not ("IWAD" or "PWAD"))
            return null;
        return WadFile.Read(data).FirstOrDefault(lump => lump.Name.Equals("TEXTMAP", StringComparison.OrdinalIgnoreCase))?.Data;
    }

    /// <summary>Why a level of the file can't be imported, or null when it can</summary>
    public static string? Check(WdcMap map)
    {
        if (MapConstants.CheckMapSize(map.Width, map.Height) is { } badSize)
            return $"{Label(map)} can't be imported: {badSize}.";
        if (map.Planes.Length == 0)
            return $"{Label(map)} has no planes.";
        return null;
    }

    public static string Label(WdcMap map) => string.IsNullOrWhiteSpace(map.Name) ? "(no name)" : map.Name;

    /// <summary>How many of a plane's tiles aren't 0</summary>
    public static int TilesInUse(WdcMap map, int plane) => map.Planes[plane].Count(tile => tile != 0);

    /// <summary>The planes the file has that a level can take, each onto the same plane</summary>
    public static IEnumerable<int> ImportablePlanes(WdcMap map) => Enumerable.Range(0, Math.Min(map.Planes.Length, MapConstants.LevelPlanes));

    /// <summary>
    /// Puts the planes onto the level as one undo step; returns how many tiles changed. A file
    /// level of another size goes at the level's top left, as much of it as fits.
    /// </summary>
    public static int Apply(MapDocument document, WdcMap source, IReadOnlyList<PlaneImport> planes, string description)
    {
        var edit = document.BeginEdit(description);
        int changed = SetPlanes(edit, source, planes);
        edit.Commit();
        return changed;
    }

    /// <summary>
    /// Puts a UWMF level's planes onto the level as one undo step, with the definitions of its own
    /// they need, and (with its things) the extra things the object plane can't hold in place of
    /// the level's; returns how many tiles changed
    /// </summary>
    public static int Apply(MapDocument document, UwmfMap source, IReadOnlyList<PlaneImport> planes, string description,
        MapObjectTranslationAsset mapdefs, Action<string>? warn = null)
    {
        // Through the level's own definitions too: the file's walls that are the same as one of
        // them are it, and new ones keep off their codes
        var map = document.Map;
        var level = UwmfTranslator.ToMapAsset(source, mapdefs.With(map.LocalDefs), warn);
        var needed = DefsFor(level.LocalDefs, planes);
        var localDefs = needed == null ? null : (map.LocalDefs ?? new MapObjectTranslationAsset()).With(needed);

        List<MapThing>? extras = null;
        if (TakesThings(planes))
        {
            int width = Math.Min(document.Width, level.Width), height = Math.Min(document.Height, level.Height);
            bool Imported(MapThing thing) => thing.TileX < width && thing.TileY < height;
            extras = [.. map.ExtraThings.Where(thing => !Imported(thing)), .. level.ExtraThings.Where(Imported)];
        }

        var edit = document.BeginEdit(description);
        int changed = SetPlanes(edit, new WdcMap(level.Name, level.Width, level.Height, level.MapData), planes);
        edit.Commit(extras, localDefs);
        return changed;
    }

    private static bool TakesThings(IReadOnlyList<PlaneImport> planes) => planes.Contains(new PlaneImport(1, 1));

    // The level's own definitions the planes imported use, or null for none
    private static MapObjectTranslationAsset? DefsFor(MapObjectTranslationAsset? local, IReadOnlyList<PlaneImport> planes)
    {
        if (local == null)
            return null;

        var needed = new MapObjectTranslationAsset();
        bool any = false;
        void Take<T>(Dictionary<int, T> from, Dictionary<int, T> to)
        {
            foreach (var (code, value) in from)
            {
                to[code] = value;
                any = true;
            }
        }

        if (planes.Any(p => p.From == 0))
        {
            Take(local.Walls, needed.Walls);
            Take(local.Doors, needed.Doors);
            if (local.Floors.AreaCount is { } areas)
            {
                needed.Floors.AreaCount = areas;
                any = true;
            }
        }
        if (planes.Any(p => p.From == 1))
            Take(local.Triggers, needed.Triggers);
        if (planes.Any(p => p.From == MapConstants.FlatPlane))
        {
            Take(local.Flats.Floor, needed.Flats.Floor);
            Take(local.Flats.Ceiling, needed.Flats.Ceiling);
        }
        return any ? needed : null;
    }

    private static int SetPlanes(MapEdit edit, WdcMap source, IReadOnlyList<PlaneImport> planes)
    {
        var document = edit.Document;
        int changed = 0;
        foreach (var (from, to) in planes)
        {
            for (int y = 0; y < Math.Min(document.Height, source.Height); y++)
            {
                for (int x = 0; x < Math.Min(document.Width, source.Width); x++)
                {
                    var value = source.Planes[from][y * source.Width + x];
                    if (document[to, x, y] != value)
                        changed++;
                    edit.Set(to, x, y, value);
                }
            }
        }
        return changed;
    }

    /// <summary>
    /// A new level of the planes: the rest as a new level is (a border of <paramref name="wall"/>
    /// round open floor when the walls aren't imported, nothing on the other planes)
    /// </summary>
    public static MapAsset NewLevel(string title, WdcMap source, IReadOnlyList<PlaneImport> planes, ushort wall, ushort floor)
    {
        var map = MapFiles.NewMap(title, wall, floor, source.Width, source.Height);
        foreach (var (from, to) in planes)
            map.MapData[to] = (ushort[])source.Planes[from].Clone();
        return map;
    }

    /// <summary>
    /// A new level of a UWMF level's planes, with the definitions of its own they need, its extra
    /// things (with its things plane), and the sky and wall height its file gives
    /// </summary>
    public static MapAsset NewLevel(string title, UwmfMap source, IReadOnlyList<PlaneImport> planes, ushort wall, ushort floor,
        MapObjectTranslationAsset mapdefs, Action<string>? warn = null)
    {
        var level = UwmfTranslator.ToMapAsset(source, mapdefs, warn);
        var map = NewLevel(title, new WdcMap(level.Name, level.Width, level.Height, level.MapData), planes, wall, floor);
        map.LocalDefs = DefsFor(level.LocalDefs, planes);
        map.Defaults = level.Defaults;
        if (TakesThings(planes))
            map.ExtraThings = level.ExtraThings;
        return map;
    }
}
