using PFWolf.Constants;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What projectiles need from the game</summary>
/// <param name="WallSpriteHit">The wall sprite panel a projectile's box at x, y (size either way) runs into among the tiles xl-xh, yl-yh, if any</param>
/// <param name="PlaySoundAt">A sound from where an actor is</param>
/// <param name="HurtPlayer">Hurts a particular player, as the acting player while it does</param>
/// <param name="HitWall">A projectile that's flown into a wall: the wall takes the damage the roll gives, if its damage type hurts it (Gameplay/DestructibleWalls.cs)</param>
internal sealed record ProjectileHooks(
    Func<int, int, int, int, int, int, long, WallSpriteSpan?> WallSpriteHit,
    Action<string, Entities.Actors.Actor> PlaySoundAt,
    Action<Entities.Actors.PlayerPawn, int, Entities.Actors.Actor> HurtPlayer,
    Action<Entities.Actors.Actor, Func<int>>? HitWall = null);

/// <summary>
/// Enemies' projectiles (Rocket/Smoke/Needle/Fire, actordefs/wolf3d/projectiles.yaml), spawned
/// into the level's actors by MapManager.SpawnAtActor: their flight and what they hit, and the
/// effects they leave (A_SpawnThing, A_Remove). Also CheckPosition, which places the death cam.
/// </summary>
internal sealed class Projectiles(
    MapManager map,
    FactionManager factions,
    GameSession session,
    ProjectileHooks hooks)
{
    /*
    =================
    =
    = A_SpawnThing
    =
    =================
    */

    // A_SpawnThing("Smoke"): spawns the given actor at this one's position (a rocket's smoke trail)
    // A_SpawnThing("GreenOoze", 128): with a chance, only that many times in 256
    internal void SpawnThing(Entities.Actors.Actor ob, string[] args)
    {
        if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
        {
            Console.WriteLine("A_SpawnThing: no actor given.");
            return;
        }

        if (args.Length > 1 && int.TryParse(args[1], out var chance) && session.Random.RndT() >= chance)
            return;

        map.SpawnAtActor(args[0], ob);
    }

    // Terminal action for one-shot effects (Smoke, a rocket's Death): the legacy chain ended on a null
    // next state, which removed the object once its last frame's tics ran out.
    internal void Remove(Entities.Actors.Actor ob) => map.MarkForRemoval(ob);

    /*
    ===================
    =
    = ProjectileTryMove
    =
    = returns true if move ok
    ===================
    */

    /*
    A projectile fired on (or at) another story than the player's carries an explicit Story (its
    shooter's) and climbs or drops (ZSpeed, MapManager.ClimbToward) toward what it was fired at.
    Whatever story its middle is in (FlightStory) is what it meets: on the player's, ActorAt[] and
    the players as ever; on another, that story's solid tiles and things (MapManager.StorySolid,
    ActorOn) and the enemies standing on it. Below the ground it's struck the floor.
    */

    /// <summary>The story a projectile's flying in: its middle's (the player's for one with no story of its own)</summary>
    internal int FlightStory(Entities.Actors.Actor ob) => ob.Story == 0 ? map.Story : MapManager.StoryAtHeight(map.MiddleHeight(ob));

    /// <summary>Climbs or drops a projectile with its ZSpeed for the tics gone by (no gravity: a straight line)</summary>
    internal static void Climb(Entities.Actors.Actor ob, uint tics)
    {
        if (ob.ZSpeed != 0)
            ob.Z += ob.ZSpeed * tics;
    }

    internal bool ProjectileTryMove(Entities.Actors.Actor ob)
    {
        const int PROJSIZE = GameConstants.ProjSize;
        int xl, yl, xh, yh, x, y;

        xl = (ob.X - PROJSIZE) >> MapConstants.TileShift;
        yl = (ob.Y - PROJSIZE) >> MapConstants.TileShift;

        xh = (ob.X + PROJSIZE) >> MapConstants.TileShift;
        yh = (ob.Y + PROJSIZE) >> MapConstants.TileShift;

        // off the player's story: its story's solid tiles and things, and the ground
        int story = FlightStory(ob);
        if (story != map.Story)
        {
            if (map.MiddleHeight(ob) < 0)
                return false;
            for (y = yl; y <= yh; y++)
                for (x = xl; x <= xh; x++)
                    if (!map.InMap(x, y) || map.ActorOn(x, y, story) is Wall or (BlockingActor and not FlownOverBlocker))
                        return false;
            return true;
        }

        //
        // check for solid walls
        //
        for (y = yl; y <= yh; y++)
            for (x = xl; x <= xh; x++)
            {
                if (!map.InMap(x, y))
                    return false;                   // the map's edge: as solid as a wall
                if (LeavingItsWall(ob, x, y))
                    continue;
                if (TileStops(ob, x, y))
                    return false;
            }

        return true;
    }

    // An OUTOFWALL projectile starts in the middle of the wall its shooter stands in, and that
    // one tile never stops it
    private static bool LeavingItsWall(Entities.Actors.Actor ob, int x, int y) =>
        ob.Shooter is { } shooter && x == shooter.TileX && y == shooter.TileY && ob.HasFlag("OUTOFWALL");

    /// <summary>
    /// Whether what's on a tile (on the player's story) its box touches stops a projectile: a
    /// wall, a door, a solid static, a wall sprite's panel, a diagonal's solid side. Enemies
    /// aren't: they're hit by the projectile's own check. With staticsByCentre a solid static
    /// stops it only once its middle is in the static's tile (bstone's ProjectileTryMove: within
    /// PROJCHECKSIZE of the static's centre each way)
    /// </summary>
    internal bool TileStops(Entities.Actors.Actor ob, int x, int y, bool staticsByCentre = false)
    {
        const int PROJSIZE = GameConstants.ProjSize;
        const long HALF = MapConstants.TileGlobal / 2;
        var check = map.ActorAt[x, y];
        if (check is null or ActorMark or FlownOverBlocker)     // the last: SOLID.PROJECTILETHROUGH
            return false;

        // a wall sprite only blocks along its panel, unless it lets projectiles through
        if (check is WallSpriteBlocker)
            return hooks.WallSpriteHit(x, y, x, y, ob.X, ob.Y, PROJSIZE) != null;

        // a diagonal only blocks on its solid side of the face
        if (map.WallShapes[x, y] is var shape and not WallShape.Square
            && !Diagonals.BoxHitsDiagonal(shape, x, y, ob.X, ob.Y, PROJSIZE))
            return false;

        if (staticsByCentre && check is BlockingActor and not TileBlocker)
            return Math.Abs(((long)x << MapConstants.TileShift) + HALF - ob.X) < HALF
                && Math.Abs(((long)y << MapConstants.TileShift) + HALF - ob.Y) < HALF;
        return true;
    }

    /*
    =================
    =
    = A_Projectile
    =
    =================
    */

    // A_Projectile(min[, max]): flies the projectile along its Angle; hitting the player deals
    // min..max damage (just min without a max), and with the HURTMONSTERS flag so does hitting
    // an enemy. The roll scales one US_RndT() across the range, so a 32-wide range is exactly
    // the legacy (US_RndT()>>3) + base.
    //
    // What a HURTMONSTERS one does to enemies can be its own: `projectile.monsterdamage` (a fixed
    // amount, no roll) and `projectile.monsterrange` (tiles each way, whatever the enemy's
    // radius; of several, the first in the order they were placed). A PIERCING one isn't used up
    // by an enemy it hits: it flies on, hitting again each time it moves within range, until a
    // wall or a player stops it or a script takes it away (game.ondamage, attacker:remove()).
    internal void Projectile(Entities.Actors.Actor ob, string[] args)
    {
        const long PROJECTILESIZE = GameConstants.ProjectileSize;
        long deltax, deltay;
        int damage = 0;
        int speed;

        speed = (int)(ob.Speed * session.Tics);

        deltax = MathUtils.FixedMul(speed, TrigTables.CosTable[ob.Angle]);
        deltay = -MathUtils.FixedMul(speed, TrigTables.SinTable[ob.Angle]);

        if (deltax > 0x10000L)
            deltax = 0x10000L;
        if (deltay > 0x10000L)
            deltay = 0x10000L;

        ob.X += (int)deltax;
        ob.Y += (int)deltay;
        Climb(ob, session.Tics);
        int story = FlightStory(ob);

        // the first player (in player order) it's on, if any, unless they're on its side (it's
        // on its thrower's: Actor.Faction); only flying on the players' story
        var hit = story != map.Story ? null : map.Players.FirstOrDefault(pawn => session.IsTargetable(pawn)
            && Math.Abs(ob.X - pawn.X) < PROJECTILESIZE && Math.Abs(ob.Y - pawn.Y) < PROJECTILESIZE
            && !factions.IsAlly(ob, pawn));

        var minDamage = args.Length > 0 && int.TryParse(args[0], out var min) ? min : 0;
        var maxDamage = args.Length > 1 && int.TryParse(args[1], out var max) ? max : minDamage;
        int Roll() => maxDamage > minDamage
            ? minDamage + session.Random.RndT() * (maxDamage - minDamage + 1) / 256
            : minDamage;

        if (!ProjectileTryMove(ob))
        {
            // a destructible wall its damage type hurts takes the hit (rolled only then)
            hooks.HitWall?.Invoke(ob, Roll);
            Burst(ob);
            return;
        }

        // A BURSTONSOLIDS projectile (Blake Stone's spit and shots) bursts harmlessly on a solid
        // thing of its own side in its way, as on a wall, unless that's PROJECTILETRANSPARENT
        // (the aliens and bosses): bstone's ProjectileTryMove with FL_PROJ_CHECK_TRANSPARENT
        if (ob.HasFlag("BURSTONSOLIDS") && SolidInTheWay(ob, story))
        {
            Burst(ob);
            return;
        }

        // A HURTMONSTERS projectile (a trap's fireball) hurts the enemies it flies into too, not
        // only the players: the nearest one within half a projectile's reach, never its shooter.
        // Any other hits an enemy of another side (factions.yaml) it flies into, as it would a
        // player; its own side's it passes by (or bursts on, BURSTONSOLIDS above). A NOTSOLID one (Blake Stone's hanging turrets,
        // electro-spheres) it flies through, as bstone's stopped only on FL_SOLID actors.
        var monster = hit != null ? null
            : MonsterRange(ob) is { } range
                ? map.ShootableActorsWithin(ob.X, ob.Y, range).FirstOrDefault(a => !ReferenceEquals(a, ob.Shooter) && map.StoryOf(a) == story
                    && !a.HasFlag("NOTSOLID"))
            : ob.HasFlag("HURTMONSTERS")
                ? map.ShootableActorsNear(ob.X, ob.Y, PROJECTILESIZE / 2).FirstOrDefault(a => !ReferenceEquals(a, ob.Shooter) && map.StoryOf(a) == story
                    && !a.HasFlag("NOTSOLID"))
                : map.ShootableActorsNear(ob.X, ob.Y, PROJECTILESIZE - 1)
                    .FirstOrDefault(a => !ReferenceEquals(a, ob.Shooter) && !factions.IsAlly(ob, a) && map.StoryOf(a) == story
                        && !a.HasFlag("NOTSOLID"));

        if (hit != null || monster != null)
        {       // hit the player (or an enemy)
            damage = hit == null ? ProjectileActions.PropertyInt(ob, "projectile.monsterdamage", -1) : -1;
            if (damage < 0)
                damage = Roll();

            if (hit != null)
                hooks.HurtPlayer(hit, damage, ob);
            else if (damage > 0)
                monster!.Damage((uint)damage, ob);

            if (hit == null && ob.HasFlag("PIERCING"))
            {
                ob.TileX = (byte)(ob.X >> MapConstants.TileShift);
                ob.TileY = (byte)(ob.Y >> MapConstants.TileShift);
                return;
            }

            // BURSTONPLAYER projectiles (Blake Stone's spit and shots) burst on the player (or
            // the enemy) as on a wall
            if (ob.HasFlag("BURSTONPLAYER") && ob.ResolvedStates.ContainsKey("Death"))
                ob.SetState("Death");
            else
                map.MarkForRemoval(ob);
            return;
        }

        ob.TileX = (byte)(ob.X >> MapConstants.TileShift);
        ob.TileY = (byte)(ob.Y >> MapConstants.TileShift);
    }

    // A HURTMONSTERS projectile's `projectile.monsterrange`, in global units; null without one
    private static long? MonsterRange(Entities.Actors.Actor ob) =>
        ob.HasFlag("HURTMONSTERS") && ob.Properties.TryGetValue("projectile.monsterrange", out var tiles)
            && ProjectileActions.TryParseTiles(Convert.ToString(tiles, System.Globalization.CultureInfo.InvariantCulture) ?? "", out var range) ? range : null;

    // A projectile against a wall (or a BURSTONSOLIDS one against a solid thing): one with a
    // Death state (rockets) blows up with its deathsound, like the legacy switch to s_boom1; the
    // rest (needles, flames, sparks) just vanish
    private void Burst(Entities.Actors.Actor ob)
    {
        if (ob.ResolvedStates.ContainsKey("Death"))
        {
            if (ob.Properties.TryGetValue("deathsound", out var hitSound) && hitSound is string hitSoundName)
                hooks.PlaySoundAt(hitSoundName, ob);
            ob.SetState("Death");
        }
        else
            map.MarkForRemoval(ob);
    }

    /// <summary>
    /// Whether a solid enemy of the projectile's own side, not its shooter and not
    /// PROJECTILETRANSPARENT, holds a tile its box (ProjSize either way, as the wall check) is on.
    /// Those of other sides it hits rather than bursting on (Projectile's own check).
    /// </summary>
    internal bool SolidInTheWay(Entities.Actors.Actor ob, int story)
    {
        const int PROJSIZE = GameConstants.ProjSize;
        int xl = (ob.X - PROJSIZE) >> MapConstants.TileShift, yl = (ob.Y - PROJSIZE) >> MapConstants.TileShift;
        int xh = (ob.X + PROJSIZE) >> MapConstants.TileShift, yh = (ob.Y + PROJSIZE) >> MapConstants.TileShift;
        for (int y = yl; y <= yh; y++)
            for (int x = xl; x <= xh; x++)
                if (map.InMap(x, y) && map.ActorOn(x, y, story) is ActorMark { Who: var who }
                    && !ReferenceEquals(who, ob.Shooter) && !who.IsRemoved && MapManager.IsSolidActor(who)
                    && !who.HasFlag("PROJECTILETRANSPARENT") && factions.IsAlly(ob, who))
                    return true;
        return false;
    }

    /*
    ===============
    =
    = CheckPosition
    =
    ===============
    */
    internal bool CheckPosition(int obx, int oby)
    {
        int x, y, xl, yl, xh, yh;
        Actor? check;

        xl = (int)((obx - GameConstants.PlayerSize) >> MapConstants.TileShift);
        yl = (int)((oby - GameConstants.PlayerSize) >> MapConstants.TileShift);

        xh = (int)((obx + GameConstants.PlayerSize) >> MapConstants.TileShift);
        yh = (int)((oby + GameConstants.PlayerSize) >> MapConstants.TileShift);

        //
        // check for solid walls
        //
        for (y = yl; y <= yh; y++)
        {
            for (x = xl; x <= xh; x++)
            {
                if (!map.InMap(x, y))
                    return false;
                check = map.ActorAt[x, y];
                if (check is not (null or ActorMark))     // only walls and solid things
                    return false;
            }
        }

        return true;
    }
}
