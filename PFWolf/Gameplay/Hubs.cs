using PFWolf.Assets;

namespace PFWolf.Gameplay;

/*
=============================================================================

                                HUB CLUSTERS

A cluster with `hub: true` (game-info) keeps its levels as they were left: going back to
one finds it as the player left it (Blake Stone's floors). Each level left is kept as a
save's level body, with its counts, until the game moves to another cluster or starts anew
(a `keep-while-away` hub's, only until the game starts anew: a safehouse between missions).
Saves hold the kept levels, the maps the player has been on (the elevator's unlocked
floors) and the player as they came into the level, which game-info's
death.restores-level-start puts them back to when they die.

=============================================================================
*/

/// <summary>A save's hub state: the levels kept, the maps been on, and the level's start</summary>
internal sealed record HubState(
    Dictionary<string, byte[]> Levels,
    HashSet<string> Visited,
    string? LevelMap,
    byte[]? LevelStart,
    Dictionary<string, int> FloorScores,
    int InformantTotal,
    HashSet<string> Unlocked,
    Dictionary<string, byte[]> Overheads);

/// <summary>The hub clusters' state: the levels kept, the floors been on or unlocked, and the floors' stats</summary>
internal sealed class Hubs(GameEngineManager engine, MapManager mapManager, GameSession session)
{
    /// <summary>The hub levels that have been left, as they were left, by map</summary>
    internal readonly Dictionary<string, byte[]> HubLevels = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The maps the player has been on this game: their floors are open in the elevator</summary>
    internal readonly HashSet<string> VisitedMaps = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Floors unlocked without having been on them (A_UnlockFloor: Planet Strike's security cubes)</summary>
    internal readonly HashSet<string> UnlockedMaps = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Each floor's overhead map (64x64 palette colors) as last seen, for the teleporter (Ui/ElevatorScreens.cs)</summary>
    internal readonly Dictionary<string, byte[]> FloorOverheads = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Each floor's overall score (0 to 300) as last left, for the mission ratio (Ui/ElevatorScreens.cs)</summary>
    internal readonly Dictionary<string, int> FloorScores = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The map the level in play came from</summary>
    internal string? LevelMap;

    /// <summary>The player as they came into the level (GameState, inventory), for death.restores-level-start</summary>
    internal byte[]? LevelStart;

    /// <summary>How many informants the level started with</summary>
    internal int InformantTotal;

    internal bool IsHubMap(string? map) =>
        map != null && engine.GetGameInfo().Maps.TryGetValue(map, out var info)
        && engine.GetGameInfo().Clusters.TryGetValue(info.Cluster, out var cluster) && cluster.Hub;

    /// <summary>The episode being played: the one whose start map is in the level's cluster</summary>
    internal EpisodeInfo? CurrentEpisode() =>
        engine.GetGameInfo().Episodes.Values.FirstOrDefault(e => ClusterOf(e.StartMap) == ClusterOf(session.GameState.MapOn));

    internal short ClusterOf(string? map) =>
        map != null && engine.GetGameInfo().Maps.TryGetValue(map, out var info) ? info.Cluster : (short)-1;

    /// <summary>The map of the level's cluster with this floor number, if any</summary>
    internal string? ClusterFloorMap(int floor)
    {
        var cluster = ClusterOf(session.GameState.MapOn);
        return engine.GetGameInfo().Maps.FirstOrDefault(m => m.Value.Cluster == cluster && m.Value.FloorNumber == floor).Key;
    }

    internal int CurrentFloorNumber() =>
        CurrentMapInfo.For(session, engine.GetGameInfo())?.FloorNumber ?? 0;

    /// <summary>Whether a floor is open in the teleporter: been on, or unlocked</summary>
    internal bool FloorOpen(string map) => VisitedMaps.Contains(map) || UnlockedMaps.Contains(map);

    /// <summary>
    /// Every floor of the level's cluster (game-info maps with a floor-number) opened in the
    /// teleporter (`unlockfloors`, Blake Stone's Backspace+U): how many weren't open
    /// </summary>
    internal int UnlockAllFloors()
    {
        var cluster = ClusterOf(session.GameState.MapOn);
        int opened = 0;
        foreach (var (map, info) in engine.GetGameInfo().Maps)
            if (info.Cluster == cluster && info.FloorNumber >= 0 && !FloorOpen(map) && UnlockedMaps.Add(map))
                opened++;
        return opened;
    }

    /// <summary>Whether a map's cluster is a hub kept while the player is away (game-info keep-while-away)</summary>
    internal bool IsKeptWhileAway(string map) =>
        engine.GetGameInfo().Maps.TryGetValue(map, out var info)
        && engine.GetGameInfo().Clusters.TryGetValue(info.Cluster, out var cluster) && cluster.Hub && cluster.KeepWhileAway;

    /// <summary>
    /// The game has moved to another cluster: the kept levels are forgotten, but those of a
    /// keep-while-away hub (a safehouse the player comes back to between missions)
    /// </summary>
    internal void ForgetLevelsAway()
    {
        foreach (var map in HubLevels.Keys.Where(m => !IsKeptWhileAway(m)).ToList())
            HubLevels.Remove(map);
        foreach (var map in FloorScores.Keys.Where(m => !IsKeptWhileAway(m)).ToList())
            FloorScores.Remove(map);
    }

    /// <summary>A new game: nothing kept, nowhere been</summary>
    internal void ResetHubs()
    {
        SwitchedFromElsewhere.Clear();
        HubLevels.Clear();
        VisitedMaps.Clear();
        UnlockedMaps.Clear();
        FloorOverheads.Clear();
        FloorScores.Clear();
        LevelMap = null;
        LevelStart = null;
    }

    internal void WriteHubState(BinaryWriter bw)
    {
        bw.Write(HubLevels.Count);
        foreach (var (map, data) in HubLevels)
        {
            bw.Write(map);
            bw.Write(data.Length);
            bw.Write(data);
        }

        bw.Write(VisitedMaps.Count);
        foreach (var map in VisitedMaps)
            bw.Write(map);

        bw.Write(LevelMap ?? "");

        bw.Write(LevelStart?.Length ?? 0);
        if (LevelStart != null)
            bw.Write(LevelStart);

        bw.Write(FloorScores.Count);
        foreach (var (map, score) in FloorScores)
        {
            bw.Write(map);
            bw.Write(score);
        }

        bw.Write(InformantTotal);

        bw.Write(UnlockedMaps.Count);
        foreach (var map in UnlockedMaps)
            bw.Write(map);
        bw.Write(FloorOverheads.Count);
        foreach (var (map, image) in FloorOverheads)
        {
            bw.Write(map);
            bw.Write(image.Length);
            bw.Write(image);
        }
    }

    internal static HubState ReadHubState(BinaryReader br)
    {
        var levels = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        for (int i = br.ReadCount(); i > 0; i--)
        {
            var map = br.ReadString();
            levels[map] = SaveFile.ReadExactly(br, br.ReadCount());
        }

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = br.ReadCount(); i > 0; i--)
            visited.Add(br.ReadString());

        var map0 = br.ReadString();
        int startLength = br.ReadCount();
        var start = startLength > 0 ? SaveFile.ReadExactly(br, startLength) : null;

        var scores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = br.ReadCount(); i > 0; i--)
            scores[br.ReadString()] = br.ReadInt32();

        int informants = br.ReadInt32();
        var unlocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = br.ReadCount(); i > 0; i--)
            unlocked.Add(br.ReadString());
        var overheads = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        for (int i = br.ReadCount(); i > 0; i--)
        {
            var map = br.ReadString();
            overheads[map] = SaveFile.ReadExactly(br, br.ReadCount());
        }

        return new HubState(levels, visited, map0.Length > 0 ? map0 : null, start, scores, informants, unlocked, overheads);
    }

    internal void RestoreHubState(HubState state)
    {
        HubLevels.Clear();
        foreach (var (map, data) in state.Levels)
            HubLevels[map] = data;
        VisitedMaps.Clear();
        VisitedMaps.UnionWith(state.Visited);
        UnlockedMaps.Clear();
        UnlockedMaps.UnionWith(state.Unlocked);
        FloorOverheads.Clear();
        foreach (var (map, image) in state.Overheads)
            FloorOverheads[map] = image;
        FloorScores.Clear();
        foreach (var (map, score) in state.FloorScores)
            FloorScores[map] = score;
        LevelMap = state.LevelMap ?? session.GameState.MapOn;
        LevelStart = state.LevelStart;
        InformantTotal = state.InformantTotal;
    }

    /*
    =============================================================================

                        THINGS SWITCHED FROM ANOTHER FLOOR

    A map-info tag-link naming another floor (Blake Stone's barrier switches, whose F8 code
    names a floor) links its switch to things on that floor of the cluster. Throwing the switch
    turns them off if they were on and on if they were off (on until a switch says otherwise),
    and they're set so each time their floor is entered, fresh or kept: bstone's barrier table,
    whose barriers follow it (3d_act2.cpp ActivateWallSwitch, UpdateBarrierTable). The switch's
    A_Message names that floor (SwitchActions). A floor left with them changed from its own
    switches keeps that, as bstone's one table entry would. Dying puts the table back as it was
    coming into the level (LevelEntry.MarkLevelStart), as bstone restores its gamestate.

    =============================================================================
    */

    /// <summary>A thing a switch on another floor works: its map and tile</summary>
    internal readonly record struct SwitchedThing(string Map, int X, int Y);

    /// <summary>The things switched from another floor, on (true) or off, by their map (game-info's name) and tile</summary>
    internal readonly Dictionary<SwitchedThing, bool> SwitchedFromElsewhere = [];

    /// <summary>What the switch on (x, y) works on another floor of the cluster, or null when it has no such link</summary>
    internal SwitchedThing? OtherFloorLink(int x, int y)
    {
        if (!mapManager.InMap(x, y) || !mapManager.OtherFloorLinks.TryGetValue(mapManager.TileIndex(x, y), out var link)
            || ClusterFloorMap(link.Floor) is not { } map)
            return null;
        return new SwitchedThing(map, link.X, link.Y);
    }

    /// <summary>
    /// The switch on (x, y) thrown: what it works on another floor goes off if it was on, on if
    /// it was off. False when it has no such link.
    /// </summary>
    internal bool SwitchOtherFloor(int x, int y)
    {
        if (OtherFloorLink(x, y) is not { } thing)
            return false;
        SwitchedFromElsewhere[thing] = !SwitchedFromElsewhere.GetValueOrDefault(thing, true);
        return true;
    }

    // The things on the level built from map that switches on other floors work, with their entries
    List<(SwitchedThing Thing, List<Entities.Actors.Actor> Actors)> SwitchedOn(string? map) =>
        map == null ? [] : [.. SwitchedFromElsewhere.Keys
            .Where(thing => thing.Map.Equals(map, StringComparison.OrdinalIgnoreCase))
            .Select(thing => (thing, mapManager.LinkedThingsAt(thing.X, thing.Y)))];

    /// <summary>The level just entered: its things switched from another floor set on or off as they were last switched</summary>
    internal void ApplySwitchedFromElsewhere()
    {
        foreach (var (thing, actors) in SwitchedOn(session.GameState.MapOn))
            foreach (var actor in actors)
                SwitchActions.SetActive(actor, SwitchedFromElsewhere[thing]);
    }

    /// <summary>The level being left: its things switched from another floor as they are now (its own switches may have changed them)</summary>
    internal void KeepSwitchedFromElsewhere()
    {
        foreach (var (thing, actors) in SwitchedOn(LevelMap))     // (MapOn may name the next map already)
            if (actors.FirstOrDefault(SwitchActions.CanBeSwitched) is { } actor)
                SwitchedFromElsewhere[thing] = !SwitchActions.IsInactive(actor);
    }

    internal void WriteSwitchedFromElsewhere(BinaryWriter bw) => WriteSwitched(bw, SwitchedFromElsewhere);

    internal static void WriteSwitched(BinaryWriter bw, Dictionary<SwitchedThing, bool> switched)
    {
        bw.Write(switched.Count);
        foreach (var (thing, on) in switched)
        {
            bw.Write(thing.Map);
            bw.Write(thing.X);
            bw.Write(thing.Y);
            bw.Write(on);
        }
    }

    internal static Dictionary<SwitchedThing, bool> ReadSwitched(BinaryReader br)
    {
        var switched = new Dictionary<SwitchedThing, bool>();
        for (int i = br.ReadCount(); i > 0; i--)
        {
            var map = br.ReadString();
            int x = br.ReadInt32(), y = br.ReadInt32();
            switched[new SwitchedThing(map, x, y)] = br.ReadBoolean();
        }
        return switched;
    }

    internal void RestoreSwitchedFromElsewhere(Dictionary<SwitchedThing, bool> switched)
    {
        SwitchedFromElsewhere.Clear();
        foreach (var (thing, on) in switched)
            SwitchedFromElsewhere[thing] = on;
    }

    /*
    =============================================================================

                                FLOOR STATS

    Blake Stone's floor ratios, as the elevator shows them: points (what the floor's counted
    enemies and treasure have given, of what they're worth: bstone's accum_points of
    total_points), informants still alive and enemies destroyed, each a percentage (100 when the
    floor has none); the floor's score is their sum, out of 300.

    =============================================================================
    */

    internal static int Ratio(int got, int total) => total == 0 ? 100 : Math.Min(got * 100 / total, 100);

    internal int InformantsAlive() =>
        mapManager.GetActors().Count(a => !a.IsRemoved && a is Entities.Actors.Informant
            && a.RuntimeFlags.Has(ObjFlags.Shootable));

    /// <summary>Points, informants and enemies, as (got, total) for the level in play</summary>
    internal (int Got, int Total)[] FloorStats() =>
    [
        (session.GameState.PointsCount, session.GameState.PointsTotal),
        (InformantsAlive(), InformantTotal),
        (session.GameState.KillCount, session.GameState.KillTotal),
    ];

    internal int FloorScore() => FloorStats().Sum(s => Ratio(s.Got, s.Total));

    /// <summary>
    /// The mission's ratio: every floor of the cluster's score (the level in play's as it
    /// stands, 100 for a floor not left yet) over 300 each
    /// </summary>
    internal int MissionRatio()
    {
        var gameInfo = engine.GetGameInfo();
        var cluster = ClusterOf(session.GameState.MapOn);
        var floors = gameInfo.Maps.Where(m => m.Value.Cluster == cluster && !string.IsNullOrEmpty(m.Value.Music)).Select(m => m.Key).ToList();
        if (floors.Count == 0)
            return 100;

        int total = floors.Sum(map => map.Equals(session.GameState.MapOn, StringComparison.OrdinalIgnoreCase)
            ? FloorScore()
            : FloorScores.GetValueOrDefault(map, 100));
        return total * 100 / (floors.Count * 300);
    }
}
