using PFWolf.Constants;
using PFWolf.Entities.Actors;

namespace PFWolf.Managers;

/// <summary>What a level body keeps of <see cref="LevelAI"/> (LevelAI.WriteState)</summary>
internal sealed record LevelAIState(int[] OutletDelays, int WarpWait, int WarpLast, int WarpChosen, bool WarpFirst, bool FloorDropGiven);

/// <summary>
/// What the level does on its own, rather than any one actor (GameHost builds it, for the level loop and setup, the player and the actors):
/// enemies coming out of wall outlets (mapdefs walls `outlet:`), Goldfire warping in at his spawn
/// sites (WARPSITE markers), the once-a-level `dropitem.onfloor` drop, and the player talking to
/// Blake Stone's actors, as bstone has them (3d_act1.cpp, 3d_act2.cpp, 3d_agent.cpp). The
/// actors themselves are <see cref="Monster"/>s and <see cref="BlakeMonster"/>s.
/// </summary>
internal sealed class LevelAI(MapManager map, LineOfSight lineOfSight, PositionalSounds sounds, GameSession session)
{
    private readonly MapManager _map = map;

    /// <summary>Sets up a fresh or loaded level's outlets and warp sites (SetupGameLevel)</summary>
    internal void OnLevelStart()
    {
        _floorDropGiven = false;
        InitOutlets();
        InitWarpSites();
    }

    /// <summary>
    /// What a level body keeps of it (save, hub level, mid-game join): each outlet's wait, the
    /// warp sites' wait and choice, and whether the floor drop's been given
    /// </summary>
    internal void WriteState(BinaryWriter bw)
    {
        bw.Write(_outlets.Count);
        foreach (var outlet in _outlets)
            bw.Write(outlet.Delay);
        bw.Write(_warpWait);
        bw.Write(_warpLast);
        bw.Write(_warpChosen);
        bw.Write(_warpFirst);
        bw.Write(_floorDropGiven);
    }

    internal static LevelAIState ReadState(BinaryReader br)
    {
        var delays = new int[br.ReadCount()];
        for (int i = 0; i < delays.Length; i++)
            delays[i] = br.ReadInt32();
        return new LevelAIState(delays, br.ReadInt32(), br.ReadInt32(), br.ReadInt32(), br.ReadBoolean(), br.ReadBoolean());
    }

    /// <summary>
    /// Puts back what a level body kept, once its actors are restored: the warp sites are found
    /// again among them (the level was built afresh, then its saved actors put in their place)
    /// </summary>
    internal void ApplyState(LevelAIState state)
    {
        InitWarpSites();
        if (state.OutletDelays.Length == _outlets.Count)
            for (int i = 0; i < _outlets.Count; i++)
                _outlets[i].Delay = state.OutletDelays[i];
        _warpWait = state.WarpWait;
        _warpLast = state.WarpLast < _warpSites.Count ? state.WarpLast : -1;
        _warpChosen = state.WarpChosen < _warpSites.Count ? state.WarpChosen : -1;
        _warpFirst = state.WarpFirst;
        _floorDropGiven = state.FloorDropGiven;
    }

    /// <summary>The outlets' and warp sites' waits as they are now, a line each (the `levelai` command)</summary>
    internal IEnumerable<string> Describe()
    {
        if (_outlets.Count == 0 && _warpSites.Count == 0)
            yield return "No wall outlets or warp sites on this level";
        foreach (var outlet in _outlets)
            yield return $"Outlet {outlet.X},{outlet.Y} ({outlet.Spec.Class}): {outlet.Delay} tics, {OutletCount(outlet)} about";
        if (_warpSites.Count > 0)
            yield return $"Warp sites ({_warpClass}): {_warpSites.Count}, wait {_warpWait} tics, last {_warpLast}, chosen {_warpChosen}, first {_warpFirst}";
        yield return $"Floor drop given: {_floorDropGiven}";
    }

    /// <summary>Runs the level's outlets and warp sites, once a tic (PlayLoop)</summary>
    internal void Tick()
    {
        TickOutlets();
        TickWarpSites();
    }

    /// <summary>Whether the player has a clear line to a tile's centre</summary>
    private bool PlayerCanSee(int tilex, int tiley)
    {
        var probe = new Entities.Actors.Actor { Name = "" };
        probe.SetPosition(tilex, tiley);
        return lineOfSight.CheckLine(probe);
    }

    /*
    =============================================================================

                                FLOOR DROPS

    =============================================================================
    */

    private bool _floorDropGiven;

    /// <summary>
    /// A `dropitem.onfloor` item (Goldfire's gold card) is only dropped once a level: true the
    /// first time it's asked for on a level, false after
    /// </summary>
    internal bool TakeFloorDrop()
    {
        if (_floorDropGiven)
            return false;
        _floorDropGiven = true;
        return true;
    }

    /*
    =============================================================================

                                WALL OUTLETS

    A wall with an `outlet:` (mapdefs walls) lets its actor out onto open floor beside it, in
    a room that joins the player's: every so many seconds (a 0xFA value on its object-plane tile,
    else its delay), as long as fewer than its max for the skill are about. One comes out where
    the player can see it, or now and then anyway, never within a tile of the player.

    =============================================================================
    */

    private sealed class Outlet
    {
        public int X, Y, Delay;
        public required Assets.MapOutletTranslation Spec;
    }

    private List<Outlet> _outlets = [];

    private void InitOutlets()
    {
        _outlets = [];
        var walls = _map.GetMapData().Walls;
        for (int y = 0; y < _map.MapHeight; y++)
            for (int x = 0; x < _map.MapWidth; x++)
                if (walls.TryGetValue(_map.MapSpot(x, y, 0), out var wall) && wall.Outlet is { Class.Length: > 0 } spec)
                {
                    var outlet = new Outlet { X = x, Y = y, Spec = spec };
                    outlet.Delay = OutletDelay(outlet);
                    _outlets.Add(outlet);
                }
    }

    private int OutletDelay(Outlet outlet)
    {
        int spot = _map.MapSpot(outlet.X, outlet.Y, 1);
        if ((spot & 0xff00) == 0xfa00)
            return 60 * (spot & 0xff);
        int min = outlet.Spec.Delay.ElementAtOrDefault(0), max = Math.Max(outlet.Spec.Delay.ElementAtOrDefault(1), min);
        return 60 * min + session.Random.RndT() * 60 * (max - min) / 256;
    }

    // A BlakeMonster that came out of an outlet keeps its tile (SeekX/SeekY, plus one), so each
    // outlet knows how many of its own are about; of any other class, every one about counts
    private int OutletCount(Outlet outlet) =>
        _map.GetActors().Count(a => !a.IsRemoved && a.RuntimeFlags.Has(ObjFlags.Shootable) && a.Name == outlet.Spec.Class
            && (a is not BlakeMonster b || b.SeekX == outlet.X + 1 && b.SeekY == outlet.Y + 1));

    /// <summary>The sides an outlet's actor can come out of, in the order they're tried (bstone's xy_offset: north, south, west, east)</summary>
    internal static readonly (int Dx, int Dy)[] OutletSides = [(0, -1), (0, 1), (-1, 0), (1, 0)];

    /// <summary>The first side of the outlet at x,y whose tile joins the player's area (CheckSpawnEA), or null</summary>
    internal static (int X, int Y)? OutletSide(int x, int y, Func<int, int, bool> joinsPlayer)
    {
        foreach (var (dx, dy) in OutletSides)
            if (joinsPlayer(x + dx, y + dy))
                return (x + dx, y + dy);
        return null;
    }

    /// <summary>
    /// Whether an outlet's actor can come out onto a tile with this ActorAt entry: an empty one, or
    /// one with a solid static (bstone refuses only a living actor there, so an alien can come out
    /// on a pillar); never a wall, door or wall sprite. Living actors are checked apart.
    /// </summary>
    internal static bool OutletTileOpen(PFWolf.Actor? at) => at is null || at.GetType() == typeof(BlockingActor);

    private void TickOutlets()
    {
        foreach (var outlet in _outlets)
        {
            var max = outlet.Spec.Max;
            if (max.Count == 0 || OutletCount(outlet) >= max[Math.Min(session.GameState.Difficulty, max.Count - 1)])
                continue;

            if (outlet.Delay > session.Tics)
            {
                outlet.Delay -= (int)session.Tics;
                continue;
            }
            outlet.Delay = 1;       // try again next tic, unless one comes out

            // Beside it, in a room joined to the player's
            var spot = OutletSide(outlet.X, outlet.Y, (x, y) =>
            {
                int area = _map.AreaAt(x, y);
                return area >= 0 && area < _map.Floors.NumAreas && session.Areas.AreaByPlayer[area] != 0;
            });
            if (spot is not { } tile || !OutletTileOpen(_map.ActorAt[tile.X, tile.Y]) || _map.IsShootableActorAt(tile.X, tile.Y)
                || Math.Abs(session.Player.TileX - tile.X) < 2 && Math.Abs(session.Player.TileY - tile.Y) < 2)
                continue;

            // Where the player can see it, or now and then anyway
            if (!PlayerCanSee(tile.X, tile.Y) && session.Random.RndT() < 200)
                continue;

            var spawned = _map.SpawnThing(tile.X, tile.Y, new Assets.MapActorTranslation { Class = outlet.Spec.Class, Angles = -1 }, countKill: false);
            if (spawned is BlakeMonster blake)
            {
                blake.SeekX = (byte)(outlet.X + 1);
                blake.SeekY = (byte)(outlet.Y + 1);
            }
            if (spawned != null && outlet.Spec.Sound.Length > 0)
                sounds.PlaySoundLocActor(outlet.Spec.Sound, spawned);
            outlet.Delay = OutletDelay(outlet);
            break;
        }
    }

    /*
    =============================================================================

                            WARP SITES (Goldfire)

    A WARPSITE marker's `warpsite.class` (Goldfire) warps in at one of the level's sites: one
    the player can see (not where he last did, when there are others), after a wait (first
    `warpsite.firstwait`, then `warpsite.wait`, both [min, max] seconds; one second on its
    `warpsite.quickfloor`), once nothing's on it and the player is more than a tile off. Only one
    is about at a time; when it's shot down (A_WarpSiteGone, on its death's first frame) a
    `warpsite.wait` starts at once, even on the quick floor, and runs while it warps out; then
    a site is picked and waited for as above (bstone's KillActor, then CheckSpawnGoldstern).

    =============================================================================
    */

    private readonly List<Entities.Actors.Actor> _warpSites = [];
    private int _warpWait, _warpLast = -1, _warpChosen = -1;
    private bool _warpFirst = true;
    private string? _warpClass;

    private void InitWarpSites()
    {
        _warpSites.Clear();
        _warpSites.AddRange(_map.GetActors().Where(a => a.HasFlag("WARPSITE")));
        _warpClass = _warpSites.Select(s => s.PropertyStrings("warpsite.class").FirstOrDefault()).FirstOrDefault(c => !string.IsNullOrEmpty(c));
        _warpFirst = true;
        _warpLast = _warpChosen = -1;
        _warpWait = _warpSites.Count > 0 ? WarpWait(_warpSites[0], first: true) : 0;
    }

    private int WarpWait(Entities.Actors.Actor site, bool first, bool quick = true)
    {
        if (quick && site.PropertyInt("warpsite.quickfloor", -1) == _map.CurrentFloorNumber)
            return 60;
        var range = site.PropertyInts(first ? "warpsite.firstwait" : "warpsite.wait");
        int min = range.ElementAtOrDefault(0), max = Math.Max(range.ElementAtOrDefault(1), min);
        return 60 * min + session.Random.RndT() * 60 * (max - min) / 256;
    }

    private void TickWarpSites()
    {
        if (_warpSites.Count == 0 || _warpClass == null)
            return;
        if (_map.GetActors().Any(a => !a.IsRemoved && a.Name == _warpClass && a.RuntimeFlags.Has(ObjFlags.Shootable)))
            return;     // it's about (once shot down and warping out, the wait runs)

        if (_warpWait > session.Tics)
        {
            _warpWait -= (int)session.Tics;
            return;
        }

        if (_warpChosen < 0)
        {
            // Pick a site the player can see
            _warpWait = 0;
            for (int i = 0; i < _warpSites.Count; i++)
            {
                if (_warpSites.Count > 1 && i == _warpLast)
                    continue;
                if (!PlayerCanSee(_warpSites[i].TileX, _warpSites[i].TileY))
                    continue;
                _warpChosen = _warpLast = i;
                _warpWait = WarpWait(_warpSites[i], _warpFirst);
                break;
            }
            return;
        }

        var site = _warpSites[_warpChosen];
        if (_map.IsShootableActorAt(site.TileX, site.TileY)
            || Math.Abs(session.Player.TileX - site.TileX) <= 1 || Math.Abs(session.Player.TileY - site.TileY) <= 1)
            return;

        _map.SpawnThing(site.TileX, site.TileY, new Assets.MapActorTranslation { Class = _warpClass }, countKill: false);
        _warpFirst = false;
        _warpChosen = -1;
    }

    /// <summary>
    /// A_WarpSiteGone: the warp site's actor is shot down; the wait for the next starts now, while
    /// it warps out, and is never the quick floor's second (bstone's KillActor)
    /// </summary>
    internal void WarpSiteGone()
    {
        if (_warpSites.Count > 0)
            _warpWait = WarpWait(_warpSites[0], first: false, quick: false);
        _warpChosen = -1;
    }

    /// <summary>A_WarpSitesOff: no more comes; the level's warp sites go (Goldfire, morphed)</summary>
    internal void WarpSitesOff()
    {
        foreach (var site in _warpSites)
            _map.MarkForRemoval(site);
        _warpSites.Clear();
        _warpChosen = -1;
    }

    /*
    =============================================================================

                                TALKING

    Holding use near a TALKATIVE actor that's friendly and in view, facing it, talks to it
    (BlakeMonster.TalkTo).

    =============================================================================
    */

    // How long until the use key held down talks again
    private int _talkDelay;

    /// <summary>The use key held with nothing to use ahead: talk to whoever's there. False if no one was talked to.</summary>
    internal bool TryTalk()
    {
        if (_talkDelay > 0)
        {
            _talkDelay = Math.Max(_talkDelay - (int)session.Tics, 0);
            return false;
        }

        const int MaxAngle = 45 / 2;
        BlakeMonster? chosen = null;
        int chosenDist = (int)GameConstants.MinActorDist;

        foreach (var ob in _map.GetActors().OfType<BlakeMonster>())
        {
            if (ob.IsRemoved || !ob.HasFlag("TALKATIVE")
                || (ob.RuntimeFlags & (ObjFlags.Friendly | ObjFlags.Visible)) != (ObjFlags.Friendly | ObjFlags.Visible)
                || Math.Abs(ob.TileX - session.Player.TileX) > 2 || Math.Abs(ob.TileY - session.Player.TileY) > 2
                || !_map.SameStory(ob, session.Player))        // talking only reaches the player's own story
                continue;

            int dist = Math.Min(Math.Abs(session.Player.X - ob.X), Math.Abs(session.Player.Y - ob.Y));
            if (dist >= chosenDist)
                continue;

            if (ob.RuntimeFlags.Has(ObjFlags.AttackMode))
            {
                ob.RuntimeFlags &= ~ObjFlags.Friendly;
                continue;
            }

            var angle = Math.Atan2(session.Player.Y - ob.Y, ob.X - session.Player.X);
            if (angle < 0)
                angle += Math.PI * 2;
            int facing = Math.Abs(session.Player.Angle - (int)(angle / (Math.PI * 2) * GameConstants.Angles));
            if (Math.Min(facing, GameConstants.Angles - facing) > MaxAngle)
                continue;

            chosen = ob;
            chosenDist = dist;
        }

        if (chosen == null)
            return false;
        _talkDelay = chosen.TalkTo() ? 20 : 120;      // an informant can be asked again sooner
        return true;
    }

    /// <summary>Use let go: the next press talks straight away</summary>
    internal void ResetTalkDelay() => _talkDelay = 0;

    /// <summary>
    /// Whether to warn the player for shooting an informant: the first time, and now and then
    /// after (BlakeMonster's)
    /// </summary>
    internal bool ShouldWarnKilledInformant()
    {
        if (_warnedKilledInformant && session.Random.RndT() >= 25)
            return false;
        _warnedKilledInformant = true;
        return true;
    }

    private bool _warnedKilledInformant;
}
