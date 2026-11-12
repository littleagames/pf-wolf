using PFWolf.Managers;

namespace PFWolf.Gameplay;

/*
=============================================================================

                            WAYS BETWEEN STORIES

How an enemy after someone on another story gets there (docs/dev/lifts-plan.md phase 4): the
level's links between stories, found as it's set up from its triggers and switch walls.

  - A lift for enemies: a switch's or trigger's A_Lift with "monsters". An enemy on one of its
    tiles while it's at rest on the enemy's story, going the way it wants, sets it off with the
    same arguments and rides it (Monster.Blocked keeps it on while it moves).
  - An A_SetStory trigger that names where it puts you (a ladder): its tile's story (plane 6,
    else the level's) to the story it gives. An enemy on a walk-over one's tile, or beside a use
    one's, takes it.

An enemy whose target's on another story heads for the nearest link from its own story that goes
the target's way (up or down), instead of for the target's tile (Monster.SeekDelta).

=============================================================================
*/

/// <summary>An A_SetStory trigger on a tile, from its story to another, landing on a tile (a ladder)</summary>
internal sealed record StoryLink(int X, int Y, int From, int To, bool Walk, int DestX, int DestY);

/// <param name="map">The level</param>
/// <param name="lifts">Its lifts</param>
internal sealed class StoryLinks(MapManager map, Lifts lifts)
{
    /// <summary>Puts an actor on a story at a tile, as A_SetStory (Gameplay/StoryActions.cs); set once it's made</summary>
    internal Func<Entities.Actors.Actor, int, (int X, int Y), bool>? SetStory { get; set; }

    // Each lift for enemies by its tag, with its A_Lift arguments, and its tiles
    readonly Dictionary<ushort, string[]> monsterLifts = [];
    readonly Dictionary<ushort, List<(int X, int Y)>> liftTiles = [];

    // The A_SetStory triggers that name a tile
    readonly List<StoryLink> ladders = [];

    // The ramps (MapManager RAMPS): their tile, the way they rise and the top of their column
    readonly List<(int X, int Y, int Dx, int Dy, int Base)> ramps = [];

    /// <summary>The level has links for enemies (most have none: nothing changes)</summary>
    internal bool Any => monsterLifts.Count > 0 || ladders.Count > 0 || ramps.Count > 0;

    internal IReadOnlyList<(int X, int Y, int Dx, int Dy, int Base)> Ramps => ramps;

    internal IReadOnlyDictionary<ushort, string[]> MonsterLifts => monsterLifts;
    internal IReadOnlyList<StoryLink> Ladders => ladders;

    /// <summary>Finds the level's links, from its triggers and switch walls (as it's set up)</summary>
    internal void Build()
    {
        monsterLifts.Clear();
        liftTiles.Clear();
        ladders.Clear();
        ramps.Clear();
        bool anyRamps = map.HasRamps;
        var data = map.GetMapData();
        for (int y = 0; y < map.MapHeight; y++)
            for (int x = 0; x < map.MapWidth; x++)
            {
                if (map.GetTrigger(x, y) is { } trigger)
                    Consider(trigger.Action, x, y, trigger.IsWalkOver);
                if (anyRamps && map.RampAt(x, y) is var (dx, dy, b))
                    ramps.Add((x, y, dx, dy, b));
                if (map.IsWallCode(x, y) && data.Walls.TryGetValue(map.MapSpot(x, y, 0), out var wall) && wall.Switch is { } sw)
                    foreach (var action in sw.Actions)
                        Consider(action, x, y, walk: false);
                // a patch's switch on a wall (patches.yaml), as a wall's
                if (x < map.PatchMap.GetLength(0) && y < map.PatchMap.GetLength(1) && map.GetPatch(x, y) is var patch and not 0
                    && data.Patches.TryGetValue(patch, out var patchDef) && patchDef.Switch is { } patchSwitch)
                    foreach (var action in patchSwitch.Actions)
                        Consider(action, x, y, walk: false);
            }
        foreach (var tag in monsterLifts.Keys)
            liftTiles[tag] = [.. lifts.Tiles(tag)];
    }

    void Consider(string action, int x, int y, bool walk)
    {
        if (string.IsNullOrWhiteSpace(action))
            return;
        var (name, args) = Entities.Actors.ActorActionRegistry.Parse(action);
        if (name == "A_Lift" && args.Any(a => a.Trim().Equals("monsters", StringComparison.OrdinalIgnoreCase))
            && map.GetTag(x, y) is var tag and not 0)
            monsterLifts[tag] = args;
        else if (name == "A_SetStory" && int.TryParse(args.ElementAtOrDefault(2), out var dx) && int.TryParse(args.ElementAtOrDefault(3), out var dy)
            && map.InMap(dx, dy))
        {
            int from = map.PlaneStory(x, y);
            if (StoryActions.ParseStory(args.ElementAtOrDefault(0), from) is { } to && to != from)
                ladders.Add(new StoryLink(x, y, from, to, walk, dx, dy));
        }
    }

    /// <summary>
    /// Where an enemy after something on another story heads (a tile), taking a link it's at as it
    /// goes; null if no link from its story goes that way (it goes for the target's tile as ever)
    /// </summary>
    internal (int X, int Y)? StepToward(Entities.Actors.Monster monster, int toStory)
    {
        int from = map.StoryOf(monster);
        if (toStory == from)
            return null;
        if (lifts.Riding(monster) != null)
            return (monster.TileX, monster.TileY);      // on its way: it stays on

        int way = Math.Sign(toStory - from);
        (int X, int Y)? best = null;
        int bestDistance = int.MaxValue;
        void Consider(int x, int y)
        {
            int distance = Math.Max(Math.Abs(x - monster.TileX), Math.Abs(y - monster.TileY));
            if (distance < bestDistance)
                (best, bestDistance) = ((x, y), distance);
        }

        // ramps: onto one from its low side (going up) or its high side (going down); on one, off
        // the side the target's way
        foreach (var r in ramps)
        {
            int low = r.Base + 1, high = r.Base + 2;
            var (lx, ly, hx, hy) = (r.X - r.Dx, r.Y - r.Dy, r.X + r.Dx, r.Y + r.Dy);
            if (monster.TileX == r.X && monster.TileY == r.Y)
            {
                if (from == high || from == low)
                    return way > 0 ? (hx, hy) : (lx, ly);
                continue;
            }
            if (from == low && way > 0)
            {
                if (monster.TileX == lx && monster.TileY == ly)
                    return (r.X, r.Y);
                Consider(lx, ly);
            }
            else if (from == high && way < 0)
            {
                if (monster.TileX == hx && monster.TileY == hy)
                    return (r.X, r.Y);
                Consider(hx, hy);
            }
        }

        foreach (var (tag, args) in monsterLifts)
        {
            if (lifts.MovingWithTag(tag) != null || LiftGoesTo(tag, args) is not { } to || Math.Sign(to - from) != way
                || lifts.TopOf(tag) is not { } top || top + 1 != from)
                continue;
            foreach (var (x, y) in liftTiles[tag])
            {
                if (x == monster.TileX && y == monster.TileY)
                {
                    lifts.Start(tag, args);         // on it: off it goes, with it on
                    return (x, y);
                }
                Consider(x, y);
            }
        }

        foreach (var ladder in ladders)
        {
            if (ladder.From != from || Math.Sign(ladder.To - from) != way)
                continue;
            bool at = ladder.Walk
                ? monster.TileX == ladder.X && monster.TileY == ladder.Y
                : Math.Abs(monster.TileX - ladder.X) + Math.Abs(monster.TileY - ladder.Y) == 1;
            if (at && SetStory?.Invoke(monster, ladder.To, (ladder.DestX, ladder.DestY)) == true)
                return (monster.TileX, monster.TileY);
            Consider(ladder.X, ladder.Y);
        }
        return best;
    }

    /// <summary>The story a lift for enemies would take its riders to from where it is now (its A_Lift arguments); null if nowhere</summary>
    internal int? LiftGoesTo(ushort tag, string[] args)
    {
        if (lifts.TopOf(tag) is not { } top)
            return null;
        string mode = (args.ElementAtOrDefault(0) ?? "").Trim().ToLowerInvariant();
        int stories = int.TryParse(args.ElementAtOrDefault(1), out var n) ? n : 1;
        int target = mode switch { "up" => top + stories, "down" => top - stories, "to" => stories - 1, _ => -1 };
        if (target < 0)
            return null;
        target = Math.Min(target, lifts.Highest(tag));
        return target == top ? null : target + 1;
    }
}
