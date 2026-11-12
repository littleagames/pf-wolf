using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Definitions;
using PFWolf.Editor.Editing;
using PFWolf.Shading;

namespace PFWolf.Editor.Data;

/// <summary>What a plane 0 value is, by the game pack's mapdefs</summary>
public enum TileKind
{
    Floor,
    Wall,
    Door,
    /// <summary>A value the mapdefs don't know: neither a wall, a door nor a floor code</summary>
    Unknown,
}

/// <summary>
/// Reads a level's planes the way the game does when it loads one (MapManager.LoadMap): which
/// plane 0 values are walls, doors and floor codes, and what each object-plane value places
/// </summary>
public sealed partial class MapTiles(GameContent content, MapAsset map, Func<MapProperties>? properties = null)
{
    private MapObjectTranslationAsset? _defs, _defsFrom;
    private MapObjectTranslationAsset? _defsOver;

    /// <summary>
    /// The mapdefs the level is read through: the game's, with the level's own over them (a UWMF
    /// level's walls, doors and flats the game's mapdefs have nothing like), as the game reads it
    /// </summary>
    public MapObjectTranslationAsset Defs
    {
        get
        {
            if (_defs == null || !ReferenceEquals(_defsFrom, content.MapDefs) || !ReferenceEquals(_defsOver, map.LocalDefs))
            {
                _defs = content.MapDefs.With(map.LocalDefs);
                _defsFrom = content.MapDefs;
                _defsOver = map.LocalDefs;
            }
            return _defs;
        }
    }

    private MapFloorsTranslation Floors => Defs.Floors;

    public GameContent Content => content;
    public MapAsset Map => map;

    /// <summary>The level's game-info entry as edited</summary>
    public MapProperties Properties => properties?.Invoke() ?? new MapProperties();

    /// <summary>The light zones that apply to the level: the default map's, with its own over them</summary>
    public Dictionary<int, ZoneProperties> Zones => Properties.EffectiveZones(content.DefaultMapInfo);

    /// <summary>
    /// The light zones as the game lights them (PFWolf.Common's ShadingResolver.ResolveZones):
    /// a zone with only ambient sound isn't one, so its tiles keep the level's light
    /// </summary>
    public Dictionary<int, ZoneState> LightZones => ShadingResolver.ResolveZones(Properties.ToShadingMapInfo(), content.DefaultMapInfo);

    /// <summary>The level's scrollers by tag (game-info scrollers; a level's own only)</summary>
    public Dictionary<int, ScrollerProperties> Scrollers => Properties.Scrollers.ToDictionary(scroller => scroller.Tag);

    public bool IsAmbush(int x, int y) => Floors.Ambush is { } ambush and >= 0 && this[0, x, y] == ambush;

    /// <summary>
    /// The texture a floor tile shows: its flat-plane floor index's (mapdefs flats), else the
    /// level's default floor; null for the floor color
    /// </summary>
    public string? FloorFlat(int x, int y)
    {
        int index = FlatValue(x, y) & 0xff;
        if (Defs.Flats.Floor.TryGetValue(index, out var flat))
            return flat;
        if (Defs.Flats.FloorSkies.ContainsKey(index))
            return null;            // a floor sky of its own: no default floor over it
        return Properties.DefaultFloor ?? content.DefaultMapInfo.DefaultFloor;
    }

    /// <summary>The texture a tile's ceiling shows, like <see cref="FloorFlat"/>: null for the ceiling color</summary>
    public string? CeilingFlat(int x, int y)
    {
        int index = FlatValue(x, y) >> 8;
        if (Defs.Flats.Ceiling.TryGetValue(index, out var flat))
            return flat;
        if (Defs.Flats.Skies.ContainsKey(index))
            return null;            // a sky of its own: no default ceiling over it
        return Properties.DefaultCeiling ?? content.DefaultMapInfo.DefaultCeiling;
    }

    /// <summary>The sky a tile shows through its ceiling of its own (mapdefs flats skies), else null</summary>
    public string? CeilingSky(int x, int y)
        => Defs.Flats.Skies.TryGetValue(FlatValue(x, y) >> 8, out var sky) && !string.IsNullOrEmpty(sky)
            && !sky.Equals("none", StringComparison.OrdinalIgnoreCase) ? sky : null;

    /// <summary>The floor sky a tile shows through its floor of its own (mapdefs flats floor-skies), else null</summary>
    public string? FloorTileSky(int x, int y)
        => Defs.Flats.FloorSkies.TryGetValue(FlatValue(x, y) & 0xff, out var sky) && !string.IsNullOrEmpty(sky)
            && !sky.Equals("none", StringComparison.OrdinalIgnoreCase) ? sky : null;

    /// <summary>
    /// A tile's flats as the game loads them: its flat-plane value, else (at 0) the level's own
    /// ceiling-floor-flats code's (MapManager.ReadMapInfo fills those tiles with it)
    /// </summary>
    public int FlatValue(int x, int y)
        => this[MapConstants.FlatPlane, x, y] is var value and not 0 ? value : CodeValues.Flats ?? 0;

    /// <summary>
    /// The level's floor and ceiling colors (#RRGGBB): its game-info entry's, else its own
    /// ceiling-floor-colors code's (Blake Stone's), else the default map's, as the game picks them
    /// </summary>
    public string? FloorColor => Properties.FloorColor ?? CodeValues.Floor ?? content.DefaultMapInfo.FloorColor;
    public string? CeilingColor => Properties.CeilingColor ?? CodeValues.Ceiling ?? content.DefaultMapInfo.CeilingColor;

    // The level's own colors and flats (the first ceiling-floor-colors and -flats codes): read once, until the level changes
    private (string? Ceiling, string? Floor, int? Flats)? _codeValues;

    /// <summary>The level changed: its colors and flats codes are read again</summary>
    public void ForgetCodeValues() => _codeValues = null;

    private (string? Ceiling, string? Floor, int? Flats) CodeValues => _codeValues ??= ReadCodeValues();

    private (string?, string?, int?) ReadCodeValues()
    {
        if (Defs.MapInfo.Count == 0)
            return (null, null, null);

        string? ceiling = null, floor = null;
        int? flats = null;
        foreach (var kind in new[] { MapInfoCodes.CeilingFloorColors, MapInfoCodes.CeilingFloorFlats })
        {
            if (LevelCodes.FirstOfKind(this, kind) is not { } code || code.X + 1 >= Width)
                continue;
            int value = this[1, code.X + 1, code.Y];
            if (kind == MapInfoCodes.CeilingFloorFlats)
                flats = value;
            else
                (ceiling, floor) = (PaletteHex(value >> 8), PaletteHex(value & 0xff));
        }
        return (ceiling, floor, flats);
    }

    private string? PaletteHex(int index)
        => index < content.Palette.Length ? $"#{content.Palette[index].Red:X2}{content.Palette[index].Green:X2}{content.Palette[index].Blue:X2}" : null;

    public const int MaxStories = 8;

    /// <summary>How tall the level's walls are, in stories, unless a tile says otherwise</summary>
    public int LevelStories => Math.Clamp(Properties.WallHeight ?? map.Defaults.WallStories ?? content.DefaultMapInfo.WallHeight, 1, MaxStories);

    /// <summary>The player's story on the level (game-info story), 1 to 8: doors and things stand on it</summary>
    public int PlayerStory => Math.Clamp(Properties.Story ?? content.DefaultMapInfo.Story, 1, MaxStories);

    /// <summary>
    /// A tile's blocks from the height plane (StoryBlocks), bottom up, as heights in stories from
    /// the ground (story 3 to 5 is 2 to 5): its own, else a wall's default (the ground to the
    /// level's height); none on open floor (MapManager.TileBlocks)
    /// </summary>
    public List<(int Bottom, int Top)> Blocks(int x, int y)
    {
        var blocks = new List<(int Bottom, int Top)>(2);
        var (lower, upper) = StoryBlocks.Decode(this[MapConstants.HeightPlane, x, y]);
        if (lower is var (start, stop))
            blocks.Add((start - 1, stop));
        else if (KindAt(x, y) == TileKind.Wall)
            blocks.Add((0, LevelStories));
        if (upper is var (start2, stop2))
            blocks.Add((start2 - 1, stop2));
        return blocks;
    }

    /// <summary>How tall a tile's wall (or door's lintel) is: the top of its highest block, else the level's height (MapManager.WallStories)</summary>
    public int Stories(int x, int y) => StoryBlocks.Decode(this[MapConstants.HeightPlane, x, y]) switch
    {
        (_, var (_, stop2)) => stop2,
        (var (_, stop), null) => stop,
        _ => LevelStories,
    };

    /// <summary>Whether a tile's block (either) takes in the player's story: it's solid there</summary>
    public bool Solid(int x, int y)
    {
        int story = PlayerStory;
        return Blocks(x, y).Any(block => block.Bottom < story && story <= block.Top);
    }

    /// <summary>
    /// The story a thing on a tile stands on (MapManager.ThingStory): its thing-story plane value
    /// (plane 6, 1 to 8), else the floor under it: the player's story where the tile's walkable on
    /// it or a block's solid there (a thing in a wall) or it's a door, else just over the highest
    /// block top under the player's story, else story 1, the ground
    /// </summary>
    public int ThingStory(int x, int y) => ThingStory(x, y, this[MapConstants.StoryPlane, x, y]);

    /// <summary>
    /// Whether a tile's solid where things are placed (MapManager.LoadMap): a door, or a wall or a
    /// floor block that takes in the player's story (a wall round the map's edge always); a thing
    /// on one isn't placed, unless it's `in-wall`. A roof (a wall under the player's story) isn't.
    /// </summary>
    public bool SolidForThings(int x, int y) => KindAt(x, y) switch
    {
        TileKind.Door => true,
        TileKind.Wall => Solid(x, y) || x == 0 || y == 0 || x == Width - 1 || y == Height - 1,
        TileKind.Floor => Solid(x, y),
        _ => false,
    };

    /// <summary>A UWMF level's things the object plane can't hold (MapAsset.ExtraThings)</summary>
    public IReadOnlyList<MapThing> ExtraThings => map.ExtraThings;

    /// <summary>A thing's story, as <see cref="ThingStory(int, int)"/>, with its own setting (a UWMF extra thing's) in place of plane 6</summary>
    public int ThingStory(int x, int y, int set)
    {
        if (set is >= 1 and <= MaxStories)
            return set;
        int story = PlayerStory, floor = 1;
        foreach (var (bottom, top) in Blocks(x, y))
        {
            if (bottom < story && story <= top)
                return story;
            if (top < story)
                floor = Math.Max(floor, top + 1);
        }
        return KindAt(x, y) == TileKind.Door ? story : floor;
    }

    /// <summary>An open floor tile with blocks of its own (a raised floor, an arch over it): their sides come from the walls ending the run (WallPosts.IsArch)</summary>
    public bool IsArch(int x, int y) => KindAt(x, y) == TileKind.Floor && StoryBlocks.Decode(this[MapConstants.HeightPlane, x, y]).Lower != null;

    /// <summary>The texture on the sides of a floor tile's blocks from its floor index (mapdefs flats sides), or null</summary>
    public string? FlatSides(int x, int y)
        => Defs.Flats.Sides.TryGetValue(FlatValue(x, y) & 0xff, out var sides) && !string.IsNullOrEmpty(sides) ? sides : null;

    /// <summary>
    /// A floor tile that's a ramp (mapdefs flats ramps:, by its floor index; MapManager RAMPS): the
    /// way it rises (toward its high side) and the top of its block from the ground (0: the
    /// ground); null for any other
    /// </summary>
    public (int Dx, int Dy, int Base)? Ramp(int x, int y)
    {
        if (!Defs.Flats.Ramps.TryGetValue(FlatValue(x, y) & 0xff, out var side))
            return null;
        (int dx, int dy) = (side ?? "").Trim().ToLowerInvariant() switch
        {
            "north" => (0, -1),
            "east" => (1, 0),
            "south" => (0, 1),
            "west" => (-1, 0),
            _ => (0, 0),
        };
        if (dx == 0 && dy == 0)
            return null;
        var blocks = Blocks(x, y);
        return (dx, dy, blocks.Count > 0 && blocks[0].Bottom == 0 ? blocks[0].Top : 0);
    }

    /// <summary>The level's sky picture name (game-info sky), or null for its ceiling color</summary>
    public string? Sky => (Properties.Sky ?? map.Defaults.Sky ?? content.DefaultMapInfo.Sky) is { Length: > 0 } sky ? sky : null;

    /// <summary>
    /// The level's floor sky (game-info floor-sky), its own else the default map's, and whether
    /// it's mirrored (LevelSetup's pick); null for the floor color
    /// </summary>
    public (string? Name, bool Mirror) FloorSky
    {
        get
        {
            var properties = Properties;
            var (name, mirror) = properties.FloorSky != null
                ? (properties.FloorSky, properties.FloorSkyMirror)
                : (content.DefaultMapInfo.FloorSky, content.DefaultMapInfo.FloorSkyMirror);
            return (name is { Length: > 0 } && !name.Equals("none", StringComparison.OrdinalIgnoreCase) ? name : null, mirror);
        }
    }

    /// <summary>
    /// The level's distance fade and light, each value from its game-info entry (as edited), else
    /// the default map's, else the game's defaults: the game's own ShadingResolver.ResolveShading;
    /// null when neither sets any
    /// </summary>
    public ShadingSettings? Shading => ShadingResolver.ResolveShading(Properties.ToShadingMapInfo(), content.DefaultMapInfo);

    /// <summary>
    /// How a tile is lit, 0 to 255, and the zone's tint (#RRGGBB) if it has one: its light
    /// zone's (<see cref="LightZones"/>, the light it shows as the level starts), else the level's
    /// </summary>
    public (int Light, string? Tint) LightAt(int x, int y, IReadOnlyDictionary<int, ZoneState> zones, int levelLight)
    {
        int zone = this[MapConstants.ZonePlane, x, y];
        if (zone != 0 && zones.TryGetValue(zone, out var state))
            return (state.Current, state.Color);
        return (levelLight, null);
    }

    /// <summary>The wall closing off a run of arch tiles from (x, y) going (dx, dy): its texture on <paramref name="face"/> (WallPosts.ArchEndTexture)</summary>
    public string? ArchEndTexture(int x, int y, int dx, int dy, string face)
    {
        do
        {
            x += dx;
            y += dy;
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return null;
        }
        while (IsArch(x, y));

        return Wall(x, y)?.WallFace(face);
    }

    /// <summary>
    /// An arch tile's underside: from a wall ending its run north or south first (the face
    /// toward the arch), else west or east (WallPosts.ArchUndersideTexture)
    /// </summary>
    public string? ArchUndersideTexture(int x, int y)
        => ArchEndTexture(x, y, 0, -1, "south") ?? ArchEndTexture(x, y, 0, 1, "north")
           ?? ArchEndTexture(x, y, -1, 0, "east") ?? ArchEndTexture(x, y, 1, 0, "west");

    /// <summary>
    /// The ceiling flat an arch tile shows underneath in place of <see cref="ArchUndersideTexture"/>:
    /// its <see cref="CeilingFlat"/> when the flat-plane ceiling index isn't 0, else null (WallPosts.UseArchCeilingFlat)
    /// </summary>
    public string? ArchCeilingFlat(int x, int y)
        => FlatValue(x, y) >> 8 == 0 ? null : CeilingFlat(x, y);

    /// <summary>
    /// An arch face's texture (its face "north", "south", "east" or "west"): that face of the wall
    /// ending the run of arch tiles in line with the face, else across it (WallPosts.OpenArch); null
    /// leaves the arch open
    /// </summary>
    public string? ArchFaceTexture(int x, int y, string face)
    {
        bool vertical = face is "east" or "west";
        int dx = vertical ? 0 : 1, dy = vertical ? 1 : 0;
        return ArchEndTexture(x, y, -dx, -dy, face) ?? ArchEndTexture(x, y, dx, dy, face)
            ?? ArchEndTexture(x, y, -dy, -dx, face) ?? ArchEndTexture(x, y, dy, dx, face);
    }

    /// <summary>A wall the player can push (its object-plane trigger runs A_PushWall)</summary>
    public bool IsPushWall(int x, int y)
        => KindAt(x, y) == TileKind.Wall && Trigger(x, y)?.Action.Contains("PushWall", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>The tiles of each tag on plane 4, for the switches' links</summary>
    public Dictionary<int, List<(int X, int Y)>> TaggedTiles()
    {
        var tags = new Dictionary<int, List<(int, int)>>();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int tag = this[MapConstants.TagPlane, x, y];
                if (tag == 0)
                    continue;
                if (!tags.TryGetValue(tag, out var tiles))
                    tags[tag] = tiles = [];
                tiles.Add((x, y));
            }
        }
        return tags;
    }

    /// <summary>A wall the player uses to set things off (mapdefs walls switch), or one with a patch that's a switch</summary>
    public bool IsSwitch(int x, int y) => Wall(x, y)?.Switch != null || PatchDef(x, y)?.Switch != null;

    /// <summary>A wall that breaks (mapdefs walls destructible): to a hit, or to an action</summary>
    public bool IsBreakable(int x, int y) => KindAt(x, y) == TileKind.Wall && Wall(x, y)?.Destructible != null;

    /// <summary>
    /// A tile that acts on everything sharing its tag: a switch, a trigger (not a push wall's) or
    /// a breakable wall with actions, which runs them as it breaks
    /// </summary>
    public bool ActsOnTag(int x, int y)
        => IsSwitch(x, y) || Trigger(x, y) != null && !IsPushWall(x, y)
           || IsBreakable(x, y) && Wall(x, y)!.Destructible!.Actions.Count > 0;

    public int Width => map.Width;
    public int Height => map.Height;

    /// <summary>
    /// A tile's value on a plane. On plane 0, the tile's own code (wall, door or floor), without
    /// the patch the high byte holds (<see cref="Patch"/>), as the game reads it.
    /// </summary>
    public ushort this[int plane, int x, int y]
        => plane >= map.MapData.Length ? (ushort)0
            : plane == 0 ? (ushort)(map.MapData[0][y * map.Width + x] & MapConstants.Plane0CodeMask)
            : map.MapData[plane][y * map.Width + x];

    /// <summary>The patch id on the tile (plane 0's high byte), 0 for none; the game only draws one on a wall</summary>
    public int Patch(int x, int y) => map.MapData[0][y * map.Width + x] >> MapConstants.PatchShift;

    /// <summary>The patch on a wall tile, when the mapdefs define it</summary>
    public MapPatchTranslation? PatchDef(int x, int y)
        => KindAt(x, y) == TileKind.Wall && Patch(x, y) is var id and not 0 ? Defs.Patches.GetValueOrDefault(id) : null;

    public TileKind KindAt(int x, int y)
    {
        int tile = this[0, x, y];
        if (tile is > 0 and <= MapConstants.MaxWallId && Defs.Walls.ContainsKey(tile))
            return TileKind.Wall;
        if (Defs.Doors.ContainsKey(tile))
            return TileKind.Door;
        return FloorCode(tile) != null ? TileKind.Floor : TileKind.Unknown;
    }

    /// <summary>Whether the tile blocks: a wall or a door, as the game reads it</summary>
    public bool IsSolid(int x, int y) => KindAt(x, y) is TileKind.Wall or TileKind.Door;

    /// <summary>What a plane 0 floor code is, or null when it isn't one</summary>
    public string? FloorCode(int tile)
    {
        if (Floors.AreaStart is { } start && Floors.AreaCount is { } count && tile >= start && tile < start + count)
            return $"area {tile - start}";
        if (Floors.HiddenAreaStart is { } hidden and > 0 && Floors.AreaCount is { } hiddenCount && tile >= hidden && tile < hidden + hiddenCount)
            return $"area {tile - hidden} (hidden on the automap)";
        if (tile == Floors.Ambush)
            return "ambush";
        if (tile == Floors.SecretExit)
            return "secret exit";
        if (Floors.Triggers?.TryGetValue(tile, out var action) == true)
            return $"trigger {action}";
        if (Floors.ActorCodes?.TryGetValue(tile, out var actorCode) == true)
            return $"enemy code: {ActorCodeText(actorCode)}";
        return null;
    }

    /// <summary>What a floors actor-code does to the enemy on it ("drops RedCard, cloaked")</summary>
    public static string ActorCodeText(MapActorCodeTranslation code)
    {
        var parts = new List<string>();
        if (code.Drop.Length > 0)
            parts.Add($"drops {code.Drop}");
        if (code.Cloak)
            parts.Add("cloaked");
        if (code.Ambush)
            parts.Add("ambush");
        if (code.Link.Length > 0)
            parts.Add($"its death works the tile the value {code.Link} of it names");
        return parts.Count > 0 ? string.Join(", ", parts) : "nothing";
    }

    public MapTextureTranslation? Wall(int x, int y)
        => KindAt(x, y) == TileKind.Wall ? Defs.Walls[this[0, x, y]] : null;

    public MapTextureTranslation? Door(int x, int y)
        => Defs.Doors.GetValueOrDefault(this[0, x, y]);

    /// <summary>
    /// The thing placed on the tile: where it isn't solid on the player's story (open floor, a roof
    /// under it: <see cref="SolidForThings"/>), or (an `in-wall` one) on a wall, as in the game;
    /// not on a tile whose value is data for the tile west of it (<see cref="IsValueTile"/>)
    /// </summary>
    public MapActorTranslation? Thing(int x, int y)
        => Defs.Things.GetValueOrDefault(this[1, x, y]) is { } thing
           && (!SolidForThings(x, y) || KindAt(x, y) == TileKind.Wall && thing.InWall)
           && !IsValueTile(x, y) ? thing : null;

    /// <summary>
    /// Whether the tile's object-plane value is data for the tile west of it: a map-info code's
    /// value, or the target of a link made there (an enemy code's, a teleporter's 0xF5 code)
    /// </summary>
    public bool IsValueTile(int x, int y)
        => x > 0 && this[1, x, y] != 0
           && (MapInfoKind(this[1, x - 1, y]) is { } kind && MapInfoCodes.HasValue(kind) || LinkFrom(x - 1, y) is { } link && link.ValueX == x);

    public MapPlayerStartTranslation? PlayerStart(int x, int y)
        => Defs.PlayerStarts.GetValueOrDefault(this[1, x, y]);

    public MapTriggerTranslation? Trigger(int x, int y)
        => Defs.Triggers.GetValueOrDefault(this[1, x, y]);

    /// <summary>The action calls a tile runs: its trigger's, and its switch wall's</summary>
    public IEnumerable<string> ActionsAt(int x, int y)
    {
        if (Trigger(x, y) is { Action.Length: > 0 } trigger)
            yield return trigger.Action;
        if (KindAt(x, y) == TileKind.Wall && Wall(x, y)?.Switch is { } sw)
            foreach (var action in sw.Actions)
                yield return action;
        if (KindAt(x, y) == TileKind.Wall && PatchDef(x, y)?.Switch is { } patchSwitch)
            foreach (var action in patchSwitch.Actions)
                yield return action;
    }

    // An action call's name and its arguments, as the game parses them (ActorActionRegistry.Parse)
    private static (string Name, string[] Args) ParseCall(string call)
    {
        int open = call.IndexOf('(');
        if (open < 0)
            return (call.Trim(), []);
        int close = call.LastIndexOf(')');
        string inner = close > open ? call[(open + 1)..close] : call[(open + 1)..];
        return (call[..open].Trim(), inner.Trim().Length == 0 ? [] : [.. inner.Split(',').Select(a => a.Trim().Trim('"'))]);
    }

    /// <summary>
    /// The tags a switch's or trigger's A_Lift works (Gameplay/Lifts.cs), with the tile that sets
    /// each off: a lift's tiles are its tag's floor tiles (<see cref="IsLiftTile"/>)
    /// </summary>
    public Dictionary<ushort, (int X, int Y)> LiftTags()
    {
        var tags = new Dictionary<ushort, (int X, int Y)>();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (this[MapConstants.TagPlane, x, y] is var tag and not 0 && ActionsAt(x, y).Any(a => ParseCall(a).Name == "A_Lift"))
                    tags.TryAdd(tag, (x, y));
        return tags;
    }

    /// <summary>Whether a tile with a lift's tag is one of its platform tiles: floor, not a door or a trigger (Lifts.IsLiftTile)</summary>
    public bool IsLiftTile(int x, int y) => KindAt(x, y) == TileKind.Floor && Trigger(x, y) == null;

    /// <summary>The A_SetStory calls on the level that name a tile (ladders): the trigger's tile and where it lands</summary>
    public IEnumerable<(int X, int Y, int ToX, int ToY)> Ladders()
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                foreach (var action in ActionsAt(x, y))
                    if (ParseCall(action) is ("A_SetStory", var args) && args.Length >= 4
                        && int.TryParse(args[2], out var tx) && int.TryParse(args[3], out var ty))
                        yield return (x, y, tx, ty);
    }

    /// <summary>
    /// Whether the mapdefs know the tile's object-plane value (0 is nothing, so known): a thing,
    /// diagonal, player start, trigger, door lock or map-info code, or data something reads (the
    /// value after a map-info code, a link's tile: <see cref="ValueUse"/>)
    /// </summary>
    public bool ObjectKnown(int x, int y)
    {
        int obj = this[1, x, y];
        if (obj == 0 || Defs.Things.ContainsKey(obj) || Defs.Diagonals.ContainsKey(obj) || Defs.PlayerStarts.ContainsKey(obj)
            || Defs.Triggers.ContainsKey(obj) || Defs.DoorLocks.ContainsKey(obj) || Defs.MapInfo.ContainsKey(obj >> 8))
            return true;

        return ValueUse(x, y) != null;
    }

    /// <summary>
    /// The mapdefs entries the tile's values could be but the mapdefs don't have (what the map
    /// marks red): a plane 0 value as a wall (1 to MaxWallId) or a door, or a floor code (the
    /// floors table, which isn't by id); a patch the wall has; an object-plane value as a thing,
    /// trigger, player start or (on a wall) a diagonal
    /// </summary>
    public IEnumerable<(string Table, int Id)> MissingDefinitions(int x, int y)
    {
        int tile = this[0, x, y];
        if (tile != 0 && KindAt(x, y) == TileKind.Unknown)
        {
            if (tile <= MapConstants.MaxWallId)
                yield return ("walls", tile);
            yield return ("doors", tile);
            yield return ("floors", tile);
        }

        int patch = Patch(x, y);
        if (patch != 0 && !Defs.Patches.ContainsKey(patch))
            yield return ("patches", patch);

        if (!ObjectKnown(x, y))
        {
            int obj = this[1, x, y];
            yield return ("things", obj);
            yield return ("triggers", obj);
            yield return ("player-starts", obj);
            if (KindAt(x, y) == TileKind.Wall)
                yield return ("diagonals", obj);
        }
    }

    /// <summary>
    /// The mapdefs entries the tile's values are (the other side of <see cref="MissingDefinitions"/>):
    /// its wall or door, the floors codes for a floor code (the table isn't by id), its patch, and
    /// each table that has its object-plane value (map-info by the high byte), unless that value is
    /// data for the tile west of it
    /// </summary>
    public IEnumerable<(string Table, int Id)> KnownDefinitions(int x, int y)
    {
        int tile = this[0, x, y];
        switch (KindAt(x, y))
        {
            case TileKind.Wall:
                yield return ("walls", tile);
                break;
            case TileKind.Door:
                yield return ("doors", tile);
                break;
            case TileKind.Floor:
                yield return ("floors", tile);
                break;
        }

        int patch = Patch(x, y);
        if (patch != 0 && Defs.Patches.ContainsKey(patch))
            yield return ("patches", patch);

        int obj = this[1, x, y];
        if (obj == 0 || IsValueTile(x, y))
            yield break;
        if (Defs.Things.ContainsKey(obj))
            yield return ("things", obj);
        if (Defs.PlayerStarts.ContainsKey(obj))
            yield return ("player-starts", obj);
        if (Defs.Triggers.ContainsKey(obj))
            yield return ("triggers", obj);
        if (Defs.Diagonals.ContainsKey(obj))
            yield return ("diagonals", obj);
        if (Defs.DoorLocks.ContainsKey(obj))
            yield return ("door-locks", obj);
        if (MapInfoKind(obj) != null)
            yield return ("map-info", obj >> 8);
    }

    /// <summary>A diagonal marker, which only shapes a wall</summary>
    public MapDiagonalTranslation? Diagonal(int x, int y)
        => KindAt(x, y) == TileKind.Wall ? Defs.Diagonals.GetValueOrDefault(this[1, x, y]) : null;

    // What breaks a destructible wall, for the status bar: ", breaks (Bullet, Melee; 40 health)"
    private static string DestructibleText(MapDestructibleTranslation? destructible) => destructible switch
    {
        null => "",
        { DamageTypes.Count: 0 } => ", breaks (to an action)",
        _ => $", breaks ({string.Join(", ", destructible.DamageTypes)}{(destructible.Health > 0 ? $"; {destructible.Health} health" : "")})",
    };

    /// <summary>A line per plane saying what's on the tile, for the status bar</summary>
    public IEnumerable<string> Describe(int x, int y)
    {
        int tile = this[0, x, y];
        yield return KindAt(x, y) switch
        {
            TileKind.Wall => $"Wall {tile}: {Faces(Defs.Walls[tile])}{(Defs.Walls[tile].Switch != null ? ", switch" : "")}{DestructibleText(Defs.Walls[tile].Destructible)}",
            TileKind.Door => $"Door {tile}: {DoorText(Defs.Doors[tile])}",
            TileKind.Floor => $"Floor {tile}: {FloorCode(tile)}",
            _ => $"Plane 0: {tile} (not in the mapdefs)",
        };

        int patch = Patch(x, y);
        if (patch != 0)
            yield return $"Patch {patch}: {PatchText(x, y, patch)}";

        int obj = this[1, x, y];
        if (obj != 0)
            yield return $"Object {obj}: {ObjectText(x, y, obj)}";

        // A UWMF level's things the object plane can't hold
        foreach (var extra in map.ExtraThings.Where(t => t.TileX == x && t.TileY == y))
        {
            var skills = extra.Skills == MapThing.AllSkills ? "" : $", skills {string.Join(",", Enumerable.Range(1, 4).Where(s => (extra.Skills & (1 << (s - 1))) != 0))}";
            int extraStory = ThingStory(x, y, extra.Story);
            var onStory = extraStory != PlayerStory || extra.Story != 0 ? $", on story {extraStory}" : "";
            yield return $"Thing {extra.Class} at {extra.X:0.##},{extra.Y:0.##} facing {extra.Angle}{(extra.Patrol ? ", patrols" : "")}{(extra.Ambush ? ", ambush" : "")}{skills}{onStory} (the level's own, not on the object plane)";
        }

        // The story things here stand on: said when it's set (plane 6) or off the player's
        int set = this[MapConstants.StoryPlane, x, y];
        int thingStory = ThingStory(x, y);
        if (set != 0 || obj != 0 && thingStory != PlayerStory)
            yield return set is >= 1 and <= MaxStories
                ? $"Thing story: {set} (plane 6){(set == PlayerStory ? ", the player's" : "")}"
                : set != 0 ? $"Thing story: {set} (not 1 to {MaxStories}: the floor under it, story {thingStory})"
                : $"Things here stand on story {thingStory}, the floor under them (the player's is {PlayerStory})";

        int flat = this[MapConstants.FlatPlane, x, y];
        if (flat != 0)
            yield return $"Flats: floor {FlatText(Defs.Flats.Floor, flat & 0xff)}, ceiling {FlatText(Defs.Flats.Ceiling, flat >> 8)}";
        if (KindAt(x, y) == TileKind.Floor && Ramp(x, y) is var (rdx, rdy, rbase))
            yield return $"Ramp: rises {(rdx > 0 ? "east" : rdx < 0 ? "west" : rdy < 0 ? "north" : "south")} from story {rbase + 1} to {rbase + 2} (flats ramps:)";

        int height = this[MapConstants.HeightPlane, x, y];
        if (height != 0)
            yield return $"Height: {BlocksText(x, y, height)}";

        int tag = this[MapConstants.TagPlane, x, y];
        if (tag != 0)
            yield return LiftTags().TryGetValue((ushort)tag, out var liftSwitch) && IsLiftTile(x, y)
                ? $"Tag: {tag} (a lift's tile: A_Lift at {liftSwitch.X},{liftSwitch.Y})"
                : $"Tag: {tag}";

        int zone = this[MapConstants.ZonePlane, x, y];
        if (zone != 0)
            yield return $"Light zone: {zone}";
    }

    /// <summary>
    /// A height-plane value's blocks and what each is on the player's story, as MapManager.DescribeBlock
    /// says it ("stories 3 to 5, overhead; stories 7 to 8, overhead"); the bare number if it isn't blocks
    /// </summary>
    public string BlocksText(int x, int y, int value)
    {
        var (lower, upper) = StoryBlocks.Decode(value);
        if (lower == null)
            return $"{value} (not stories: ignored)";
        int story = PlayerStory;
        string Describe((int Start, int Stop) block) => $"stories {block.Start} to {block.Stop}"
            + (block.Start <= story && story <= block.Stop ? ", solid" : block.Stop < story ? ", floor below the player" : ", overhead");
        return Describe(lower.Value) + (upper is { } second ? "; " + Describe(second) : "");
    }

    private string ObjectText(int x, int y, int obj)
    {
        // The value of a code or link west of it, whatever the value itself might look like
        if (IsValueTile(x, y))
            return LinkFrom(x - 1, y) is { } westLink && westLink.ValueX == x
                ? $"the value of the {westLink.Description} west of it: {LinkText(westLink)}"
                : $"{ValueUse(x, y)}: 0x{obj:X4}, {MapInfoText(x - 1, y, this[1, x - 1, y], MapInfoKind(this[1, x - 1, y])!)}";
        if (Thing(x, y) is { } thing)
        {
            var details = new List<string> { thing.Class };
            if (thing.Angles != 0 || thing.Patrol != 0)
                details.Add($"facing {thing.Angles}");
            if (thing.Patrol != 0)
                details.Add("patrols");
            if (thing.MinSkill > 0)
                details.Add($"skill {thing.MinSkill + 1}+");
            if (content.BrokenThingReason(thing.Class) is { } reason)
                details.Add($"broken: {reason}");
            return string.Join(", ", details);
        }
        if (PlayerStart(x, y) is { } start)
            return $"{(start.Deathmatch ? "deathmatch start" : "player start")}, facing {start.Angles}";
        if (Trigger(x, y) is { } trigger)
            return $"{trigger.Action} ({trigger.Activation}{(trigger.Secret ? ", secret" : "")})";
        if (Diagonal(x, y) is { } diagonal)
            return $"diagonal {diagonal.Shape}";
        if (LinkFrom(x, y) is { } link)
            return LinkText(link);
        if (MapInfoKind(obj) is { } info)
            return MapInfoText(x, y, obj, info);
        if (KindAt(x, y) == TileKind.Door && Defs.DoorLocks.TryGetValue(obj, out var item))
            return $"door lock: {item}";
        if (KindAt(x, y) == TileKind.Door)
            return $"not a door lock, so the game doesn't use it ({obj >> 8}, {obj & 0xff} as a tile)";
        if (ValueUse(x, y) is { } use)
            return use;
        if (Defs.Things.ContainsKey(obj))
            return "a thing, but on a wall or door solid on the player's story, so it isn't placed (only `in-wall` ones go on walls)";
        if (Defs.DoorLocks.TryGetValue(obj, out var lockItem))
            return $"door lock ({lockItem}), but not on a door";
        return "not in the mapdefs";
    }

    private string PatchText(int x, int y, int patch)
    {
        if (!Defs.Patches.TryGetValue(patch, out var def))
            return "not in the mapdefs";
        if (KindAt(x, y) != TileKind.Wall)
            return $"{def.Texture}, but not on a wall, so it isn't drawn";
        return PatchDescription(def);
    }

    /// <summary>A patch's texture, faces, story and switch, as the status bar and palette show it</summary>
    public static string PatchDescription(MapPatchTranslation patch)
    {
        var details = new List<string> { patch.Texture };
        if (patch.Sides.Count > 0)
            details.Add(string.Join("/", patch.Sides));
        if (patch.Story != 1)
            details.Add(patch.Story == 0 ? "every story" : $"story {patch.Story}");
        if (patch.Switch is { } patchSwitch)
            details.Add(patchSwitch.Remove ? "switch, once" : "switch");
        return string.Join(", ", details);
    }

    private static string Faces(MapTextureTranslation textures)
    {
        var faces = new[] { textures.North, textures.East, textures.South, textures.West }.Distinct().ToList();
        return faces.Count == 1 ? faces[0] : $"N {textures.North}, E {textures.East}, S {textures.South}, W {textures.West}";
    }

    private static string DoorText(MapTextureTranslation door)
    {
        var details = new List<string> { door.Vertical ? "vertical" : "horizontal", door.Vertical ? door.East : door.North };
        if (!string.IsNullOrEmpty(door.Lock))
            details.Add($"locked: {door.Lock}");
        if (door.Locks.Count > 0)
            details.Add(door.LocksNeeded > 0 && door.LocksNeeded < door.Locks.Count
                ? $"needs {door.LocksNeeded} of: {string.Join(", ", door.Locks)}"
                : $"needs all of: {string.Join(", ", door.Locks)}");
        if (!string.IsNullOrEmpty(door.OpensFrom))
            details.Add($"opens from the {door.OpensFrom}");
        if (door.ShootThrough)
            details.Add("shoot-through");
        return string.Join(", ", details);
    }

    private static string FlatText(Dictionary<int, string> flats, int index)
        => flats.TryGetValue(index, out var name) ? $"{index} ({name})" : $"{index} (the map's default)";
}
