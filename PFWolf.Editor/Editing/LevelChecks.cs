using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Editor.Data;

namespace PFWolf.Editor.Editing;

public enum CheckSeverity
{
    Error,
    Warning,
}

/// <summary>Something wrong with a level, and the tile it's at (-1 when it's the level as a whole)</summary>
public sealed record LevelProblem(CheckSeverity Severity, string Message, int X = -1, int Y = -1)
{
    public bool HasTile => X >= 0;

    public override string ToString()
        => $"{(Severity == CheckSeverity.Error ? "Error" : "Warning")}: {(HasTile ? $"({X}, {Y})  " : "")}{Message}";
}

/// <summary>
/// What's wrong with a level that the game would trip over or that's likely a mistake: player
/// starts, values the mapdefs don't know, doors without walls, patches off walls, switches and
/// tags that link to nothing, light zones with no definition, floor on the level's edge and rooms
/// the player can't reach
/// </summary>
public static class LevelChecks
{
    /// <summary>Switch actions that act on whatever shares the switch's tag</summary>
    private static readonly string[] TaggedActions =
        ["A_OpenDoor", "A_CloseDoor", "A_ToggleDoor", "A_MoveWall", "A_SetWall", "A_Activate", "A_Deactivate", "A_SmartSwitch",
         "A_RemoveWall", "A_BreakWall", "A_DamageWall"];

    /// <param name="inGameInfo">Whether game-info lists the level</param>
    /// <param name="mapName">The level's name (MAP01), to tell whether the game ever goes there; null: it does</param>
    /// <summary>
    /// The thing-story plane (plane 6) and the stories things stand on: a value that isn't a story,
    /// a thing set inside a block on its story, a door's tile set off the player's story (doors only
    /// work on theirs), and an item off the player's story, which can't be picked up
    /// </summary>
    internal static void CheckThingStories(MapTiles tiles, List<LevelProblem> problems)
    {
        var notStory = new Dictionary<int, (int X, int Y, int Count)>();
        var inBlock = new Dictionary<int, (int X, int Y, int Count)>();
        var offDoor = new Dictionary<int, (int X, int Y, int Count)>();
        var itemsOff = new Dictionary<int, (int X, int Y, int Count)>();
        int story = tiles.PlayerStory;

        void CheckThing(int x, int y, string className, int set)
        {
            int on = tiles.ThingStory(x, y, set);
            if (set is >= 1 and <= MapTiles.MaxStories && tiles.KindAt(x, y) == TileKind.Door && set != story)
                Count(offDoor, set, x, y);
            else if (set is >= 1 and <= MapTiles.MaxStories && tiles.Blocks(x, y).Any(block => block.Bottom < set && set <= block.Top))
                Count(inBlock, set, x, y);
            if (on != story && tiles.Content.IsItem(className))
                Count(itemsOff, on, x, y);
        }

        for (int y = 0; y < tiles.Height; y++)
            for (int x = 0; x < tiles.Width; x++)
            {
                int set = tiles[MapConstants.StoryPlane, x, y];
                if (set > MapTiles.MaxStories)
                    Count(notStory, set, x, y);
                if (tiles.Thing(x, y) is { } thing)
                    CheckThing(x, y, thing.Class, set);
            }
        foreach (var extra in tiles.ExtraThings)
            if (extra.TileX >= 0 && extra.TileY >= 0 && extra.TileX < tiles.Width && extra.TileY < tiles.Height)
                CheckThing(extra.TileX, extra.TileY, extra.Class, extra.Story);

        foreach (var (value, (x, y, count)) in notStory)
            problems.Add(new(CheckSeverity.Warning, $"thing story {value} isn't a story (1 to {MapTiles.MaxStories}), so things there stand on the floor under them ({count} {Tiles(count)})", x, y));
        foreach (var (value, (x, y, count)) in inBlock)
            problems.Add(new(CheckSeverity.Warning, $"a thing set on story {value} is inside a block on that story ({count} {Tiles(count)})", x, y));
        foreach (var (value, (x, y, count)) in offDoor)
            problems.Add(new(CheckSeverity.Warning, $"a thing on a door's tile set on story {value}: off the player's story ({story}) a door's tile is solid ({count} {Tiles(count)})", x, y));
        foreach (var (value, (x, y, count)) in itemsOff)
            problems.Add(new(CheckSeverity.Warning, $"an item on story {value} can't be picked up: items are only picked up on the player's story ({story}) ({count} {Tiles(count)})", x, y));
    }

    /// <summary>
    /// The ways between stories (docs/dev/lifts-plan.md): a lift switch whose tag has no floor
    /// tiles to lift, a ramp floor index off a floor tile, a ramp whose low side can't be walked
    /// onto it from or whose high side can't be walked off it to (solid on that story), and a
    /// ladder (A_SetStory naming a tile) that lands somewhere solid
    /// </summary>
    public static void CheckStoryWays(MapTiles tiles, List<LevelProblem> problems)
    {
        int playerStory = tiles.PlayerStory;
        bool SolidOn(int x, int y, int story) =>
            x <= 0 || y <= 0 || x >= tiles.Width - 1 || y >= tiles.Height - 1
            || tiles.KindAt(x, y) == TileKind.Door && story != playerStory
            || tiles.Blocks(x, y).Any(block => block.Bottom < story && story <= block.Top);

        foreach (var (tag, (sx, sy)) in tiles.LiftTags())
        {
            bool any = false;
            for (int y = 0; y < tiles.Height && !any; y++)
                for (int x = 0; x < tiles.Width && !any; x++)
                    any = tiles[MapConstants.TagPlane, x, y] == tag && tiles.IsLiftTile(x, y);
            if (!any)
                problems.Add(new(CheckSeverity.Warning, $"A_Lift works tag {tag}, which has no floor tiles to lift (a lift's tiles are its tag's floor tiles: not walls, doors or triggers)", sx, sy));
        }

        for (int y = 0; y < tiles.Height; y++)
            for (int x = 0; x < tiles.Width; x++)
            {
                if (tiles.Ramp(x, y) is not var (dx, dy, b))
                    continue;
                if (tiles.KindAt(x, y) != TileKind.Floor)
                {
                    problems.Add(new(CheckSeverity.Warning, "a ramp floor index (flats ramps:) on a wall or door does nothing: ramps are floor tiles", x, y));
                    continue;
                }
                if (SolidOn(x - dx, y - dy, b + 1))
                    problems.Add(new(CheckSeverity.Warning, $"a ramp's low side ({x - dx}, {y - dy}) is solid on story {b + 1}: no one can walk onto it from there", x, y));
                if (SolidOn(x + dx, y + dy, b + 2))
                    problems.Add(new(CheckSeverity.Warning, $"a ramp's high side ({x + dx}, {y + dy}) is solid on story {b + 2}: no one can walk off its top", x, y));
            }

        foreach (var (x, y, tx, ty) in tiles.Ladders())
        {
            var action = tiles.ActionsAt(x, y).First(a => a.TrimStart().StartsWith("A_SetStory", StringComparison.Ordinal));
            var first = action[(action.IndexOf('(') + 1)..].Split(',')[0].Trim().Trim('"');
            int from = tiles[MapConstants.StoryPlane, x, y] is var set and >= 1 and <= MapTiles.MaxStories ? set : playerStory;
            if (!int.TryParse(first, out var n))
                continue;
            int story = first.StartsWith('+') || first.StartsWith('-') ? from + n : n;
            if (tx < 0 || ty < 0 || tx >= tiles.Width || ty >= tiles.Height || story is < 1 or > MapTiles.MaxStories)
                problems.Add(new(CheckSeverity.Warning, $"A_SetStory lands off the map or story {story} isn't a story (1 to {MapTiles.MaxStories})", x, y));
            else if (SolidOn(tx, ty, story))
                problems.Add(new(CheckSeverity.Warning, $"A_SetStory lands on ({tx}, {ty}), solid on story {story}: it never goes", x, y));
        }
    }

    public static List<LevelProblem> Run(MapTiles tiles, bool inGameInfo, string? mapName = null)
    {
        var problems = new List<LevelProblem>();
        var defs = tiles.Defs;

        if (!inGameInfo)
            problems.Add(new(CheckSeverity.Warning, "game-info doesn't list this level: only the map command gets there, and finishing it stops the game; saving the level lists it in the mod's game-info"));

        // Player starts: the game uses the last one it comes to
        var starts = new List<(int X, int Y)>();
        var unknownFloor = new Dictionary<int, (int X, int Y, int Count)>();
        var unknownObjects = new Dictionary<int, (int X, int Y, int Count)>();
        var unknownPatches = new Dictionary<int, (int X, int Y, int Count)>();
        var brokenThings = new Dictionary<string, (int X, int Y, int Count)>();
        var unusedDoorValues = new Dictionary<int, (int X, int Y, int Count)>();
        var unnamedWalls = new Dictionary<int, (int X, int Y, int Count)>();
        var destructibleProblems = new Dictionary<string, (int X, int Y, int Count)>();
        var puzzleProblems = new Dictionary<string, (int X, int Y, int Count)>();
        var notStories = new Dictionary<int, (int X, int Y, int Count)>();
        var oldArches = new Dictionary<int, (int X, int Y, int Count)>();
        var toName = tiles.Content.ChunksToName;
        int doors = 0;
        (int X, int Y) firstPastDoorLimit = (-1, -1);
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                int tile = tiles[0, x, y], obj = tiles[1, x, y];
                var kind = tiles.KindAt(x, y);

                if (kind == TileKind.Unknown)
                    Count(unknownFloor, tile, x, y);
                else if (toName.Count > 0 && kind == TileKind.Wall && tiles.Wall(x, y) is { } wall
                         && new[] { wall.North, wall.South, wall.East, wall.West }.Any(toName.ContainsKey))
                    Count(unnamedWalls, tile, x, y);

                if (tiles.PlayerStart(x, y) is { Deathmatch: false })
                    starts.Add((x, y));

                if (obj != 0 && kind == TileKind.Door && !defs.DoorLocks.ContainsKey(obj) && tiles.LinkFrom(x, y) == null)
                    Count(unusedDoorValues, 0, x, y);
                else if (obj != 0)
                    CheckObject(tiles, problems, unknownObjects, brokenThings, x, y, obj, kind);

                if (kind == TileKind.Door)
                {
                    CheckDoor(tiles, problems, x, y);
                    if (++doors == MapConstants.MaxDoors + 1)
                        firstPastDoorLimit = (x, y);
                }

                if (tiles.Patch(x, y) is var patch and not 0)
                    CheckPatch(tiles, problems, unknownPatches, x, y, patch, kind);

                if (kind == TileKind.Wall && tiles.Wall(x, y)?.Destructible is { } destructible)
                    CheckDestructible(tiles, problems, destructibleProblems, x, y, tile, destructible);

                if (kind == TileKind.Wall)
                    CheckPuzzleSwitch(tiles, puzzleProblems, x, y);

                int height = tiles[MapConstants.HeightPlane, x, y];
                if (height != 0 && PFWolf.Definitions.StoryBlocks.Decode(height).Lower == null)
                    Count(notStories, height, x, y);
                else if (PFWolf.Definitions.StoryBlocks.IsPlain(height) && kind == TileKind.Floor)
                    Count(oldArches, height, x, y);
            }
        }

        foreach (var (value, (x, y, count)) in notStories)
            problems.Add(new(CheckSeverity.Warning, $"height {value} isn't stories (1 to 8, as 3-5, or 1-2,4-8 with a second block above the first), "
                + $"so the tile takes its default ({count} {Tiles(count)})", x, y));

        foreach (var (value, (x, y, count)) in oldArches)
            problems.Add(new(CheckSeverity.Warning, (value == 1
                ? "height 1 on open floor is a block on story 1: before blocks had a start it was nothing (Level → Convert old arches clears it; typed 1-1 it's kept as a block)"
                : $"height {value} on open floor is a block from story 1 to {value}: before blocks had a start it was an arch from story 2 "
                  + $"(Level → Convert old arches makes it 2-{value}; typed 1-{value} it's kept as a block)") + $" ({count} {Tiles(count)})", x, y));

        // The player's story: the level's walls should reach it, and the start mustn't be in a block
        int story = tiles.PlayerStory;
        // (meant, on a rooftop: some tiles' own blocks are solid there)
        bool ownBlockOnStory = false;
        for (int y = 0; y < tiles.Height && !ownBlockOnStory; y++)
            for (int x = 0; x < tiles.Width && !ownBlockOnStory; x++)
            {
                var (lower, upper) = PFWolf.Definitions.StoryBlocks.Decode(tiles[MapConstants.HeightPlane, x, y]);
                ownBlockOnStory = lower is var (s, e) && s <= story && story <= e || upper is var (s2, e2) && s2 <= story && story <= e2;
            }
        if (tiles.LevelStories < story && !ownBlockOnStory)
            problems.Add(new(CheckSeverity.Warning, $"the walls run up to story {tiles.LevelStories} (wall height), under the player's story {story}: "
                + "no tile has a block of its own (plane 3) there, so nothing but the doors is solid, and the player walks over the rest"));
        if (starts.Count > 0 && tiles.Solid(starts[^1].X, starts[^1].Y))
            problems.Add(new(CheckSeverity.Error, $"the player starts in a block that's solid on their story ({story})", starts[^1].X, starts[^1].Y));

        CheckThingStories(tiles, problems);
        CheckStoryWays(tiles, problems);

        if (doors > MapConstants.MaxDoors)
            problems.Add(new(CheckSeverity.Error, $"{doors} doors: the game takes {MapConstants.MaxDoors} at most, and stops on this one",
                firstPastDoorLimit.X, firstPastDoorLimit.Y));

        if (starts.Count == 0)
        {
            // A level the game never goes to (Blake Stone's unused slots) can do without one
            if (mapName == null || tiles.Content.IsLevelGoneTo(mapName))
                problems.Add(new(CheckSeverity.Error, "no player start"));
            else
                problems.Add(new(CheckSeverity.Warning, "no player start (game-info never goes to this level, so it's only the map command's problem)"));
        }
        else if (starts.Count > 1)
        {
            foreach (var (x, y) in starts.Take(starts.Count - 1))
                problems.Add(new(CheckSeverity.Warning, $"{starts.Count} player starts: the game uses the last one, at ({starts[^1].X}, {starts[^1].Y}), not this", x, y));
        }

        foreach (var (value, (x, y, count)) in unknownFloor)
        {
            // 0 is nothing at all: the game takes it as open floor, as it does any value it doesn't know
            if (value == 0)
                problems.Add(new(CheckSeverity.Warning, $"plane 0 value 0 isn't a floor code, so it's open floor in no area ({count} {Tiles(count)})", x, y));
            else
                problems.Add(new(CheckSeverity.Error, $"plane 0 value {value} isn't a wall, door or floor code in the mapdefs ({count} {Tiles(count)})", x, y));
        }
        foreach (var (_, (x, y, count)) in unusedDoorValues)
            problems.Add(new(CheckSeverity.Warning, $"{count} {(count == 1 ? "door holds an object value" : "doors hold object values")} that {(count == 1 ? "isn't a door lock" : "aren't door locks")}, which the game doesn't use", x, y));
        foreach (var (value, (x, y, count)) in unknownObjects)
            problems.Add(new(CheckSeverity.Warning, $"object code {value} isn't in the mapdefs, so nothing's placed ({count} {Tiles(count)})", x, y));
        foreach (var (reason, (x, y, count)) in brokenThings)
            problems.Add(new(CheckSeverity.Warning, $"{reason}, so nothing shows ({count} {Tiles(count)})", x, y));
        foreach (var (value, (x, y, count)) in unnamedWalls)
        {
            var wall = defs.Walls[value];
            var names = new[] { wall.North, wall.South, wall.East, wall.West }.Where(toName.ContainsKey).Distinct(StringComparer.OrdinalIgnoreCase);
            problems.Add(new(CheckSeverity.Warning, $"wall {value} shows {string.Join(" and ", names)}, which the raw data mod hasn't named yet "
                + $"(the art browser's Name… does it) ({count} {Tiles(count)})", x, y));
        }
        foreach (var (value, (x, y, count)) in unknownPatches)
            problems.Add(new(CheckSeverity.Warning, $"patch {value} isn't in the mapdefs patches, so nothing's drawn ({count} {Tiles(count)})", x, y));
        foreach (var (reason, (x, y, count)) in destructibleProblems)
            problems.Add(new(CheckSeverity.Warning, $"{reason} ({count} {Tiles(count)})", x, y));
        foreach (var (reason, (x, y, count)) in puzzleProblems)
            problems.Add(new(CheckSeverity.Warning, $"{reason} ({count} {Tiles(count)})", x, y));

        CheckTags(tiles, problems);
        CheckLevelCodes(tiles, problems, mapName);
        CheckZones(tiles, problems);
        CheckWeather(tiles, problems);
        CheckEmitters(tiles, problems);
        if (starts.Count > 0)
            CheckReach(tiles, problems, starts[^1]);

        return problems.OrderBy(problem => problem.Severity).ToList();
    }

    // A weather name the game has no kind of: the level has none, with a warning in the game's log
    private static void CheckWeather(MapTiles tiles, List<LevelProblem> problems)
    {
        var weather = tiles.Properties.Weather ?? tiles.Content.DefaultMapInfo.Weather;
        if (string.IsNullOrWhiteSpace(weather) || weather.Equals(WeatherInfo.None, StringComparison.OrdinalIgnoreCase))
            return;
        if (!WeatherInfo.TypesOf(tiles.Content.GameInfo).ContainsKey(weather))
            problems.Add(new(CheckSeverity.Warning, $"weather '{weather}' isn't a kind game-info's weather-types or the built-in ones have, so the level has none"));
    }

    // A thing whose class (or a state of it) runs an emitter particles.yaml hasn't got: the game
    // runs nothing for it, with a warning. Told once a class, at its first thing.
    private static void CheckEmitters(MapTiles tiles, List<LevelProblem> problems)
    {
        var emitters = tiles.Content.Assets.FindInGamePackIfAny<ParticlesAsset>("particles")?.Emitters ?? [];
        var checkedClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                if (tiles[1, x, y] is var obj and not 0 && tiles.Defs.Things.TryGetValue(obj, out var thing)
                    && thing.Class is { Length: > 0 } className && checkedClasses.Add(className))
                {
                    var missing = tiles.Content.EmittersOf(className).Where(name => !emitters.ContainsKey(name)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    if (missing.Count > 0)
                        problems.Add(new(CheckSeverity.Warning, $"{className} runs {string.Join(" and ", missing)}, which particles.yaml hasn't got (unless a script's game.defineemitter makes {(missing.Count == 1 ? "it" : "them")}), so {(missing.Count == 1 ? "it throws" : "they throw")} nothing out", x, y));
                }
            }
        }
    }

    private static void CheckObject(MapTiles tiles, List<LevelProblem> problems, Dictionary<int, (int, int, int)> unknown,
        Dictionary<string, (int, int, int)> broken, int x, int y, int obj, TileKind kind)
    {
        var defs = tiles.Defs;
        bool solid = tiles.SolidForThings(x, y);

        // Data for the tile west of it (a map-info value, a link's target), whatever it looks like
        if (tiles.IsValueTile(x, y) || kind == TileKind.Door && defs.DoorLocks.ContainsKey(obj))
            return;

        if (defs.Things.TryGetValue(obj, out var thing))
        {
            // an `in-wall` thing (a trap shooter) is placed on a wall, though not on a door
            if (solid && !(thing.InWall && kind == TileKind.Wall))
                problems.Add(new(CheckSeverity.Warning, $"{thing.Class} is on a {(kind == TileKind.Door ? "door" : kind == TileKind.Wall ? "wall" : "block")} solid on the player's story, so it isn't placed", x, y));
            else if (tiles.Content.BrokenThingReason(thing.Class) is { } reason)
                Count(broken, reason, x, y);
            return;
        }
        if (defs.Diagonals.ContainsKey(obj))
        {
            if (kind != TileKind.Wall)
                problems.Add(new(CheckSeverity.Warning, "a diagonal marker on a tile that isn't a wall does nothing", x, y));
            return;
        }

        if (!tiles.ObjectKnown(x, y))
            Count(unknown, obj, x, y);
    }

    /// <summary>
    /// A patch (plane 0's high byte) only goes on a wall, and only shows on its faces that look
    /// out onto open floor (not the side of a door's frame toward the door)
    /// </summary>
    private static void CheckPatch(MapTiles tiles, List<LevelProblem> problems, Dictionary<int, (int, int, int)> unknown, int x, int y, int patch, TileKind kind)
    {
        if (kind != TileKind.Wall)
        {
            problems.Add(new(CheckSeverity.Warning, $"patch {patch} is on {(kind == TileKind.Door ? "a door" : "open floor")}: patches only go on walls, so it's left out", x, y));
            return;
        }
        if (!tiles.Defs.Patches.TryGetValue(patch, out var def))
        {
            Count(unknown, patch, x, y);
            return;
        }

        var faces = new[] { ("north", x, y - 1), ("east", x + 1, y), ("south", x, y + 1), ("west", x - 1, y) };
        if (!faces.Any(face => def.IsOn(face.Item1) && face.Item2 >= 0 && face.Item3 >= 0 && face.Item2 < tiles.Width && face.Item3 < tiles.Height
                               && tiles.KindAt(face.Item2, face.Item3) == TileKind.Floor))
            problems.Add(new(CheckSeverity.Warning, $"patch {patch} isn't on a face that looks onto open floor, so it never shows", x, y));
    }

    /// <summary>
    /// A destructible wall (walls.yaml `destructible:`): its `to` has to be a wall, its stages
    /// can't go round, its animation has to be one animdefs has (playing once, else it breaks at
    /// once), what it spawns a class, and its damage types ones something in play deals; on the
    /// level's edge it never breaks. Each reason is told once, with how many tiles it's on.
    /// </summary>
    private static void CheckDestructible(MapTiles tiles, List<LevelProblem> problems, Dictionary<string, (int, int, int)> found,
        int x, int y, int tile, MapDestructibleTranslation destructible)
    {
        if (destructible.To != 0 && !tiles.Defs.Walls.ContainsKey(destructible.To))
            Count(found, $"wall {tile} breaks into wall {destructible.To}, which isn't in the mapdefs walls, so it's gone instead", x, y);
        else if (StagesRound(tiles.Defs, tile) is { } round)
            Count(found, $"wall {tile}'s stages go round ({string.Join(" → ", round)}), so it's never gone", x, y);
        if (tiles.Content.Actors.Count > 0)
        {
            foreach (var spawn in destructible.Spawn.Where(spawn => spawn.Length > 0 && !tiles.Content.Actors.ContainsKey(spawn)))
                Count(found, $"wall {tile} leaves {spawn}, which isn't in the actordefs, so it isn't left", x, y);
        }
        var dealt = tiles.Content.DamageTypesDealt;
        if (dealt.Count > 0 && destructible.DamageTypes.Where(type => !dealt.Contains(type)).ToList() is { Count: > 0 } notDealt)
            Count(found, $"wall {tile} breaks to {string.Join(" and ", notDealt)}, which no weapon, missile or blast deals, "
                + "so only actions and scripts break it that way", x, y);
        if (destructible.Animation is { Length: > 0 } animation
            && tiles.Content.Assets.FindAnimation<TextureAsset>(animation) is not { Loops: false })
            Count(found, $"wall {tile}'s animation {animation} isn't an animdefs animation that plays once, so it breaks at once", x, y);
        if (x == 0 || y == 0 || x == tiles.Width - 1 || y == tiles.Height - 1)
            Count(found, $"wall {tile} breaks, but on the level's edge it never does", x, y);
    }

    /// <summary>
    /// A wall's stages (its `to`, that one's `to`...) when they come back round to one before,
    /// from the wall to the one it comes back to; null when they end
    /// </summary>
    private static List<int>? StagesRound(MapObjectTranslationAsset defs, int wall)
    {
        var stages = new List<int> { wall };
        for (int next = defs.Walls[wall].Destructible?.To ?? 0;
             next != 0 && defs.Walls.TryGetValue(next, out var stage);
             next = stage.Destructible?.To ?? 0)
        {
            if (stages.Contains(next))
                return [.. stages, next];
            stages.Add(next);
        }
        return null;
    }

    /// <summary>The switches on a tile: its wall's and its patch's</summary>
    private static IEnumerable<MapSwitchTranslation> Switches(MapTiles tiles, int x, int y)
    {
        if (tiles.Wall(x, y)?.Switch is { } wallSwitch)
            yield return wallSwitch;
        if (tiles.PatchDef(x, y)?.Switch is { } patchSwitch)
            yield return patchSwitch;
    }

    /// <summary>A door slides into the walls on either side of it</summary>
    private static void CheckDoor(MapTiles tiles, List<LevelProblem> problems, int x, int y)
    {
        var door = tiles.Door(x, y)!;
        bool Wall(int tx, int ty) => tiles.Map.Width > tx && tx >= 0 && ty >= 0 && ty < tiles.Height && tiles.KindAt(tx, ty) == TileKind.Wall;

        var (a, b, sides) = door.Vertical
            ? (Wall(x, y - 1), Wall(x, y + 1), "north and south")
            : (Wall(x - 1, y), Wall(x + 1, y), "west and east");
        if (!a || !b)
            problems.Add(new(CheckSeverity.Warning, $"door without walls on both its sides ({sides}) to slide into", x, y));
    }

    private static void CheckTags(MapTiles tiles, List<LevelProblem> problems)
    {
        var tagged = tiles.TaggedTiles();
        var switchTags = new HashSet<int>();

        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                var switches = tiles.SwitchesAt(x, y).ToList();
                if (switches.Count == 0)
                {
                    // A floor trigger, and a destructible wall with actions, act on their tag as a switch does
                    if (tiles[MapConstants.TagPlane, x, y] is var own and not 0
                        && (tiles.Trigger(x, y) != null || tiles.Wall(x, y)?.Destructible is { Actions.Count: > 0 }))
                        switchTags.Add(own);
                    continue;
                }

                int tag = tiles[MapConstants.TagPlane, x, y];
                bool needsTag = switches.Any(sw => sw.Actions.Any(action => TaggedActions.Any(name => action.StartsWith(name, StringComparison.OrdinalIgnoreCase))));
                if (tag == 0)
                {
                    if (needsTag && switches.All(sw => string.IsNullOrEmpty(sw.Link)))
                        problems.Add(new(CheckSeverity.Warning, "switch without a tag: its actions have nothing to act on", x, y));
                    continue;
                }

                switchTags.Add(tag);
                if (needsTag && tagged[tag].Count == 1)
                    problems.Add(new(CheckSeverity.Warning, $"switch with tag {tag}, which nothing else has", x, y));
            }
        }

        foreach (var (tag, tiles2) in tagged.Where(tag => !switchTags.Contains(tag.Key)))
            problems.Add(new(CheckSeverity.Warning, $"tag {tag} is on {tiles2.Count} {Tiles(tiles2.Count)}, but no switch has it", tiles2[0].X, tiles2[0].Y));
    }

    /// <summary>
    /// Blake Stone's map-info codes and links: a code with no tile after it for its value, a
    /// second level-wide code (only the first counts), a hint past the end of its text, a link to
    /// a tile with nothing it can work, a teleporter to a floor the mission doesn't have, and a
    /// mission floor with no way off it
    /// </summary>
    private static void CheckLevelCodes(MapTiles tiles, List<LevelProblem> problems, string? mapName)
    {
        var defs = tiles.Defs;
        var firstOfKind = new Dictionary<string, (int X, int Y)>(StringComparer.OrdinalIgnoreCase);
        var moreOfKind = new Dictionary<string, (int X, int Y, int Count)>(StringComparer.OrdinalIgnoreCase);
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                if (tiles.IsValueTile(x, y))
                    continue;
                int obj = tiles[1, x, y];
                if (tiles.MapInfoKind(obj) is { } kind)
                {
                    if (MapInfoCodes.HasValue(kind) && x + 1 >= tiles.Width)
                        problems.Add(new(CheckSeverity.Warning, $"a {kind} code on the level's east edge has no tile after it for its value", x, y));
                    if (LevelCodes.IsLevelWide(kind))
                    {
                        // A later colors code on open floor changes the colors as the player steps onto it
                        if (!firstOfKind.ContainsKey(kind))
                            firstOfKind[kind] = (x, y);
                        else if (!tiles.IsWalkOnColors(x, y))
                            Count(moreOfKind, kind, x, y);
                    }
                    if (MapInfoCodes.HintText(kind) is { } text && tiles.Content.HintMessages(text) is { Count: > 0 } messages
                        && (obj & 0xff) is var number && (number < 1 || number > messages.Count))
                        problems.Add(new(CheckSeverity.Warning, $"hint {number} of {text}, which has {messages.Count}, so it's never said", x, y));
                    if ((obj & 0xff00) == 0xf400 && IsTeleporter(tiles, x, y) && !HasFloor(tiles, mapName, obj & 0xff))
                        problems.Add(new(CheckSeverity.Warning, $"a teleporter to floor {obj & 0xff}, which the mission doesn't have, so it does nothing", x, y));
                }

                if (tiles.LinkFrom(x, y) is not { OnThisFloor: true } link)
                    continue;
                if (link.ToX >= tiles.Width || link.ToY >= tiles.Height)
                    problems.Add(new(CheckSeverity.Warning, $"{link.Description} to ({link.ToX}, {link.ToY}), off the level", x, y));
                else if (LinkTargetProblem(tiles, link) is { } problem)
                    problems.Add(new(CheckSeverity.Warning, $"{link.Description} to ({link.ToX}, {link.ToY}): {problem}", x, y));
            }
        }

        foreach (var (kind, (x, y, count)) in moreOfKind)
            problems.Add(new(CheckSeverity.Warning,
                $"{count} more {kind} {(count == 1 ? "code" : "codes")}: the game takes only the first, at ({firstOfKind[kind].X}, {firstOfKind[kind].Y}), "
                + "so these do nothing" + (kind.Equals(MapInfoCodes.CeilingFloorColors, StringComparison.OrdinalIgnoreCase)
                    ? " (one on open floor, its low byte 0, changes the colors as the player steps onto it)" : ""), x, y));

        CheckWayOff(tiles, problems, mapName);
    }

    // What's wrong with what a link points at, or null when it's something the link can work
    private static string? LinkTargetProblem(MapTiles tiles, ObjectLink link)
    {
        int x = link.ToX, y = link.ToY;
        var kind = tiles.KindAt(x, y);
        switch (link.Kind)
        {
            case ObjectLinkKind.Teleport:
                return kind is TileKind.Floor ? null : "not open floor, so the player can't come out there";
            case ObjectLinkKind.DoorLink:
                return kind is TileKind.Door ? null : "not a door, so nothing opens with it";
            case ObjectLinkKind.TagLink:
            case ObjectLinkKind.SwitchLink:
                // A barrier (or what's joined to one), a door or another switch
                return tiles.Thing(x, y) != null || kind == TileKind.Door || tiles.IsSwitch(x, y) ? null : "there's nothing there for the switch to work";
            default:
                // A smart switch works a door, a wall switch or an actor
                return tiles.Thing(x, y) != null || kind == TileKind.Door || tiles.IsSwitch(x, y) ? null : "there's nothing there to work";
        }
    }

    private static bool IsTeleporter(MapTiles tiles, int x, int y)
        => tiles.SwitchesAt(x, y).Any(sw => sw.Actions.Any(action => action.StartsWith("A_Teleport", StringComparison.OrdinalIgnoreCase)));

    // Whether the level's cluster has a floor of that number (a teleporter's 0xF4nn), as HubActions finds it
    private static bool HasFloor(MapTiles tiles, string? mapName, int floor)
    {
        if (mapName == null || tiles.Content.GameInfo is not { } gameInfo || tiles.Content.MapInfoOf(mapName) is not { } info)
            return true;
        return gameInfo.Maps.Values.Any(map => map.Cluster == info.Cluster && map.FloorNumber == floor && !string.IsNullOrEmpty(map.Music));
    }

    /// <summary>
    /// A mission floor (a hub cluster's) needs a way off it: an elevator or teleporter panel
    /// (A_FloorSelect), a teleporter wall, or a floor code that ends the mission
    /// </summary>
    private static void CheckWayOff(MapTiles tiles, List<LevelProblem> problems, string? mapName)
    {
        if (mapName == null || tiles.Content.GameInfo is not { } gameInfo || tiles.Content.MapInfoOf(mapName) is not { } info
            || !gameInfo.Clusters.TryGetValue(info.Cluster, out var cluster) || !cluster.Hub
            || tiles.Content.Maps.FirstOrDefault(map => map.Name.Equals(mapName, StringComparison.OrdinalIgnoreCase)) is { Unused: true })
            return;

        var triggers = tiles.Defs.Floors.Triggers ?? [];
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                if (tiles.SwitchesAt(x, y).Any(sw => sw.Actions.Any(action => action.StartsWith("A_FloorSelect", StringComparison.OrdinalIgnoreCase)
                                                                            || action.StartsWith("A_Teleport", StringComparison.OrdinalIgnoreCase)
                                                                            || action.StartsWith("A_Exit", StringComparison.OrdinalIgnoreCase)))
                    || triggers.TryGetValue(tiles[0, x, y], out var action) && action.StartsWith("A_Victory", StringComparison.OrdinalIgnoreCase))
                    return;
            }
        }
        problems.Add(new(CheckSeverity.Warning, "no way off this floor: no elevator or teleporter panel, teleporter wall or way out"));
    }

    private static void CheckZones(MapTiles tiles, List<LevelProblem> problems)
    {
        var zones = tiles.Zones;
        var reported = new HashSet<int>();
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                int zone = tiles[MapConstants.ZonePlane, x, y];
                if (zone != 0 && !zones.ContainsKey(zone) && reported.Add(zone))
                    problems.Add(new(CheckSeverity.Warning, $"light zone {zone} isn't defined in the level properties, so it's lit as the level", x, y));
            }
        }
    }

    /// <summary>Switch actions that move a tagged wall out of the way, change it or take it away</summary>
    private static readonly string[] WallMovingActions = ["A_MoveWall", "A_SetWall", "A_RemoveWall", "A_BreakWall", "A_DamageWall"];

    /// <summary>
    /// The open floor the player can't get to from the start: through floor and doors, and
    /// through pushwalls, walls a switch moves, changes or takes away, walls that break to a hit
    /// (a destructible block with damage types), and diagonal walls, which open or are half open
    /// </summary>
    private static void CheckReach(MapTiles tiles, List<LevelProblem> problems, (int X, int Y) start)
    {
        var movedTags = new HashSet<int>();
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                // a switch's actions, or a floor trigger's (A_RemoveWall on a walk trigger)
                var actions = tiles.SwitchesAt(x, y).SelectMany(sw => sw.Actions).Append(tiles.Trigger(x, y)?.Action ?? "");
                if (tiles[MapConstants.TagPlane, x, y] is var tag and not 0
                    && actions.Any(action => WallMovingActions.Any(name => action.StartsWith(name, StringComparison.OrdinalIgnoreCase))))
                    movedTags.Add(tag);
            }
        }

        bool Passable(int x, int y) => tiles.KindAt(x, y) switch
        {
            TileKind.Floor or TileKind.Door => true,
            TileKind.Wall => tiles.Trigger(x, y) != null || tiles.Diagonal(x, y) != null
                             || tiles.Wall(x, y)?.Destructible is { DamageTypes.Count: > 0 }
                             || (!tiles.IsSwitch(x, y) && movedTags.Contains(tiles[MapConstants.TagPlane, x, y])),
            _ => false,
        };

        var reached = Flood(tiles, start.X, start.Y, Passable);

        // Floor on the level's edge the player can get to (out of reach it does no harm). The game
        // keeps the player on the level, as id's E1M3 and Spear's floor 15 need, but it's open to the void.
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                if (reached[y * tiles.Width + x] && (x == 0 || y == 0 || x == tiles.Width - 1 || y == tiles.Height - 1))
                    problems.Add(new(CheckSeverity.Warning, "the player can get to the level's edge here: it isn't walled in", x, y));
            }
        }

        var seen = new bool[tiles.Width * tiles.Height];
        for (int y = 0; y < tiles.Height; y++)
        {
            for (int x = 0; x < tiles.Width; x++)
            {
                if (reached[y * tiles.Width + x] || seen[y * tiles.Width + x] || tiles.KindAt(x, y) != TileKind.Floor)
                    continue;

                // A room nobody gets to: say how big, and what's in it
                var room = Flood(tiles, x, y, Passable);
                int size = 0, things = 0;
                for (int i = 0; i < room.Length; i++)
                {
                    if (!room[i])
                        continue;
                    seen[i] = true;
                    size++;
                    if (tiles.Thing(i % tiles.Width, i / tiles.Width) != null)
                        things++;
                }
                problems.Add(new(CheckSeverity.Warning,
                    $"{size} {Tiles(size)} of floor the player can't reach from the start{(things > 0 ? $", with {things} {(things == 1 ? "thing" : "things")}" : "")}", x, y));
            }
        }
    }

    private static bool[] Flood(MapTiles tiles, int x, int y, Func<int, int, bool> passable)
    {
        var reached = new bool[tiles.Width * tiles.Height];
        var queue = new Queue<(int X, int Y)>();
        reached[y * tiles.Width + x] = true;
        queue.Enqueue((x, y));
        while (queue.Count > 0)
        {
            var (tx, ty) = queue.Dequeue();
            foreach (var (nx, ny) in new[] { (tx - 1, ty), (tx + 1, ty), (tx, ty - 1), (tx, ty + 1) })
            {
                if (nx < 0 || ny < 0 || nx >= tiles.Width || ny >= tiles.Height || reached[ny * tiles.Width + nx] || !passable(nx, ny))
                    continue;
                reached[ny * tiles.Width + nx] = true;
                queue.Enqueue((nx, ny));
            }
        }
        return reached;
    }

    // A switch with a puzzle (its `puzzle`, or A_Puzzle in its actions): one no script makes does
    // nothing as it's used; a skip-item that isn't a class, or a broken wall or patch the mapdefs
    // don't know, is a mistake
    private static void CheckPuzzleSwitch(MapTiles tiles, Dictionary<string, (int X, int Y, int Count)> problems, int x, int y)
    {
        if (tiles.PuzzleAt(x, y) is not { } puzzle)
            return;
        if (!tiles.Content.PuzzleNames.Contains(puzzle.Name, StringComparer.OrdinalIgnoreCase))
            Count(problems, $"{puzzle.Source}'s puzzle \"{puzzle.Name}\" isn't made by any script (game.puzzle), so using it does nothing", x, y);

        bool onPatch = puzzle.Source.StartsWith("patch", StringComparison.Ordinal);
        var sw = onPatch ? tiles.PatchDef(x, y)?.Switch : tiles.Wall(x, y)?.Switch;
        if (sw == null)
            return;
        if (sw.SkipItem.Length > 0 && !tiles.Content.Actors.ContainsKey(sw.SkipItem))
            Count(problems, $"{puzzle.Source}'s skip-item \"{sw.SkipItem}\" isn't an actordefs class", x, y);
        if (sw.Broken > 0 && (onPatch ? !tiles.Defs.Patches.ContainsKey(sw.Broken) : !tiles.Defs.Walls.ContainsKey(sw.Broken)))
            Count(problems, $"{puzzle.Source}'s broken {(onPatch ? "patch" : "wall")} {sw.Broken} isn't in the mapdefs", x, y);
    }

    private static void Count<T>(Dictionary<T, (int X, int Y, int Count)> counts, T value, int x, int y) where T : notnull
        => counts[value] = counts.TryGetValue(value, out var seen) ? (seen.X, seen.Y, seen.Count + 1) : (x, y, 1);

    private static string Tiles(int count) => count == 1 ? "tile" : "tiles";
}
