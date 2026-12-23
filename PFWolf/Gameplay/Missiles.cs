using PFWolf.Constants;
using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What missiles, blasts and barriers need from the game</summary>
/// <param name="ProjectileTryMove">Whether a projectile can be where it is (not in a wall or a solid thing)</param>
/// <param name="PlaySoundAt">A sound from where an actor is</param>
/// <param name="HurtPlayer">Hurts a particular player, as the acting player while it does</param>
/// <param name="MissileHitWall">A missile that's flown into a wall: the wall takes the damage the roll gives, if its damage type hurts it (Gameplay/DestructibleWalls.cs)</param>
/// <param name="BlastHitWall">A blast reaching the wall on a tile: the same</param>
/// <param name="ClearLine3D">Whether a line in 3D (global coordinates, heights in texels from the ground) is clear (LineOfSight.CheckLine3D); a blast reaches other stories along one</param>
/// <param name="SkillBlastDamageTaken">The skill's blast-damage-taken: how much of a blast that isn't an attack a player takes (none given: all of it)</param>
/// <param name="BlastPlayerDamage">game-info blasts.player-damage: what a player in any blast takes, whatever the blast deals (0 or none given: the blast's own)</param>
/// <param name="BlastsThroughMovingDoors">game-info blasts.through-moving-doors: whether a blast spreads through a door that's opening or closing (none given: only an open one), and does nothing going off on a door's tile</param>
/// <param name="BlastFlash">game-info blasts.flash: the class spawned on each thing a blast hurts (none given or empty: no flash)</param>
/// <param name="MissilesStepEachTic">game-info rules.missiles-step-each-tic: whether a missile flies its tics one at a time, stopped by the tiles solid things hold (none given: the whole frame at once)</param>
/// <param name="TileStopsMissile">Whether what's on a tile a missile flying a tic at a time touches stops it, a solid static only once its middle's in that tile (Projectiles.TileStops; none given: ProjectileTryMove for the whole box)</param>
internal sealed record MissileHooks(
    Func<Entities.Actors.Actor, bool> ProjectileTryMove,
    Action<string, Entities.Actors.Actor> PlaySoundAt,
    Action<Entities.Actors.PlayerPawn, int, Entities.Actors.Actor> HurtPlayer,
    Action<Entities.Actors.Actor, Func<int>>? MissileHitWall = null,
    Action<Entities.Actors.Actor, int, int, Func<int>>? BlastHitWall = null,
    Func<long, long, double, long, long, double, bool>? ClearLine3D = null,
    Func<double>? SkillBlastDamageTaken = null,
    Func<int>? BlastPlayerDamage = null,
    Func<bool>? BlastsThroughMovingDoors = null,
    Func<string?>? BlastFlash = null,
    Func<bool>? MissilesStepEachTic = null,
    Func<Entities.Actors.Actor, int, int, bool>? TileStopsMissile = null);

/// <summary>
/// The player's weapons can throw missiles (A_FireMissile) that fly until they hit a wall, a
/// solid thing or an enemy, then go to their Death state, which can blow up (A_Explode) and
/// hurt everything shootable around it. A weapon with `weapon.chargetics` only fires with a
/// full charge and takes that long to charge again (Blake Stone's auto charge pistol).
///
/// Actors that block their tile only part of the time (Blake Stone's barriers) block and free it
/// with A_BlockTile / A_UnblockTile, and A_ShockNearby hurts a player who comes too close.
/// </summary>
internal sealed class Missiles(
    MapManager map,
    FactionManager factions,
    Doors doors,
    PlayerWeapons weapons,
    PlayerAttacks attacks,
    PlayerStats stats,
    GameSession session,
    MissileHooks hooks)
{
    internal void Register()
    {
        Entities.Actors.ActorActionRegistry.Register("A_FireMissile", FireMissile);
        Entities.Actors.ActorActionRegistry.Register("A_Missile", Missile);
        Entities.Actors.ActorActionRegistry.Register("A_Explode", Explode);
        Entities.Actors.ActorActionRegistry.Register("A_BlockTile", BlockTile);
        Entities.Actors.ActorActionRegistry.Register("A_UnblockTile", UnblockTile);
        Entities.Actors.ActorActionRegistry.Register("A_ShockNearby", ShockNearby);
    }

    /// <summary>
    /// A_FireMissile("Grenade"[, spread[, "power"]]): the weapon in hand throws a missile the way
    /// the player faces, turned up to spread degrees either way at random, from just in front of
    /// them, if there's ammo (and charge) for it. The missile's `speed` is in 1/65536 tile a tic,
    /// and `speed.random` adds up to that much more at random. With "power" it's thrown as hard
    /// as the throw was cooked (A_HoldCharge): that share of its speed, a quarter at least
    /// (Midnight Assault's GrenadeAttack), and the cooking starts again. The missile's
    /// `spawn.rolls` and `spread.mask` draw its random numbers as Blake Stone's grenade did.
    /// </summary>
    internal void FireMissile(Entities.Actors.Actor weapon, string[] args)
    {
        const int ANGLES = GameConstants.Angles;
        if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
        {
            Console.WriteLine("A_FireMissile: no missile given.");
            return;
        }
        if (WeaponInHand.LayerHoldsFire(weapon, session) || !weapons.IsLoaded(session.PlayerState.Weapon) || !weapons.TakeCharge())
            return;

        var player = session.Player;
        var missile = map.SpawnAtActor(args[0], player);
        if (missile == null)
            return;

        // `spread.mask: M` (bstone's grenade): the speed's rolled first, then the angle, turned
        // M/2 - (a random number & M) degrees, and wrapped as bstone did (0 or less: 359 more,
        // over 359: 359 less). Else the angle first, up to spread degrees either way, then the speed
        int spread = args.Length > 1 && int.TryParse(args[1], out var s) ? Math.Max(s, 0) : 0;
        if (missile.PropertyInt("spread.mask", 0) is > 0 and var mask)
        {
            missile.Speed = ReadMissileSpeed(missile);
            int turned = player.Angle + mask / 2 - (session.Random.RndT() & mask);
            turned = turned <= 0 ? turned + 359 : turned > 359 ? turned - 359 : turned;
            missile.Angle = (short)((turned % ANGLES + ANGLES) % ANGLES);
        }
        else
        {
            int angle = player.Angle + (spread > 0 ? session.Random.RndT() % (2 * spread + 1) - spread : 0);
            missile.Angle = (short)((angle % ANGLES + ANGLES) % ANGLES);
            missile.Speed = ReadMissileSpeed(missile);
        }

        // where it's thrown from, for its `missile.range` (A_Missile)
        if (missile.PropertyInt("missile.range", 0) > 0)
            (missile.Temp1, missile.Temp2) = (player.TileX, player.TileY);
        // Its height in the air, and how fast that rises (`z`, `zspeed`: Missiles.Fall)
        missile.Z = PropertyDouble(missile, "z", 0);
        missile.ZSpeed = PropertyDouble(missile, "zspeed", 0);
        if (args.Skip(2).Any(a => a.Trim().Equals("power", StringComparison.OrdinalIgnoreCase)))
        {
            missile.Speed = ThrowSpeed(missile.Speed, session.PlayerState.WeaponPower);
            missile.ZSpeed = missile.ZSpeed * Math.Clamp(session.PlayerState.WeaponPower, 25, 100) / 100;
            session.PlayerState.WeaponPower = 0;
        }
        missile.Shooter = player;
        missile.TicCount = 1;

        // At an enemy in the sights on another story, one that doesn't fall flies up or down to it
        if (PropertyDouble(missile, "gravity", 0) == 0 && map.AnyEnemyOffStory()
            && attacks.AimedTarget() is { } aimed && !map.OnPlayersStory(aimed))
            map.AimAcrossStories(missile, player, aimed);

        // Just in front of the player, so one fired point blank at a wall still shows its blast
        const int ahead = (int)(9L * GameConstants.MinDist / 8);
        missile.X += MathUtils.FixedMul(ahead, TrigTables.CosTable[missile.Angle]);
        missile.Y -= MathUtils.FixedMul(ahead, TrigTables.SinTable[missile.Angle]);
        missile.TileX = (byte)(missile.X >> MapConstants.TileShift);
        missile.TileY = (byte)(missile.Y >> MapConstants.TileShift);

        attacks.PlayAttackSound();
        session.MadeNoise = true;
        weapons.UseAmmo();
    }

    static double PropertyDouble(Entities.Actors.Actor actor, string key, double fallback) =>
        actor.Properties.TryGetValue(key, out var value)
            && double.TryParse(value?.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)
            ? d : fallback;

    /// <summary>
    /// A missile's height for a tic's worth of flight: its `gravity` (texels a tic, each tic)
    /// takes from how fast it's rising, and that moves it, down to its `zfloor` (where its art
    /// meets the floor), where it stops falling and stays (Midnight Assault's grenade arc)
    /// </summary>
    internal static (double Z, double ZSpeed) Fall(double z, double zspeed, double gravity, double floor, int tics)
    {
        if (zspeed == 0 && (gravity <= 0 || z <= floor))
            return (z, zspeed);
        zspeed -= gravity * tics;
        z += zspeed * tics;
        return z <= floor ? (floor, 0) : (z, zspeed);
    }

    /// <summary>A cooked throw's speed: power (0-100) per cent of the full speed, 25 at least</summary>
    internal static int ThrowSpeed(int fullSpeed, int power) => fullSpeed * Math.Clamp(power, 25, 100) / 100;

    internal int ReadMissileSpeed(Entities.Actors.Actor missile)
    {
        int speed = missile.Properties.TryGetValue("speed", out var v) && int.TryParse(v?.ToString(), out var n) ? n : 0x1c00;
        if (missile.Properties.TryGetValue("speed.random", out var r) && int.TryParse(r?.ToString(), out var extra) && extra > 0)
            speed += session.Random.RndT() * extra / 256;
        return speed;
    }

    /// <summary>
    /// A_Missile(min, max[, "bounce"]): a player's missile's think. It flies along its angle, and
    /// up and down too when it has a `gravity` (from its `z` and `zspeed` as it was fired);
    /// meeting a wall, a solid thing or something shootable (not the player), it hurts that
    /// min..max and goes to its Death state. With bounce, a wall turns it back off it at half the
    /// speed, with its `bouncesound`, as Midnight Assault's grenade (its Death then comes from its
    /// states running out: its fuse). What stops it can be struck or blasted open too (HitSolid).
    /// With "modulo" the damage is min plus a random number's remainder by the range's size
    /// (DamageRoll). With `missile.range: N` it goes to its Expire state (else Death) N tiles from
    /// the thrower's tile.
    /// </summary>
    internal void Missile(Entities.Actors.Actor ob, string[] args)
    {
        // up and down as it flies, with a gravity (Missiles.Fall); without, straight up or down
        // to a target on another story (Projectiles.Climb)
        double gravity = PropertyDouble(ob, "gravity", 0);
        if (gravity == 0 && ob.Story != 0)
            Projectiles.Climb(ob, session.Tics);
        else
            (ob.Z, ob.ZSpeed) = Fall(ob.Z, ob.ZSpeed, gravity, PropertyDouble(ob, "zfloor", 0), (int)session.Tics);
        int story = ob.Story == 0 ? map.Story : MapManager.StoryAtHeight(map.MiddleHeight(ob));

        // one not thrown (summoned) flies its missile.range from where it first moves (no thrower
        // stands on 0,0: it's the map's edge)
        if (ob.Temp1 == 0 && ob.Temp2 == 0 && ob.PropertyInt("missile.range", 0) > 0)
            (ob.Temp1, ob.Temp2) = (ob.TileX, ob.TileY);

        // With game-info rules.missiles-step-each-tic (Blake Stone) it flies the frame's tics a tic at a
        // time, each step checked (bstone's ProjectileTryMove), so a fast one can't pass over an
        // enemy between frames; else the whole frame's flight at once
        bool stepped = hooks.MissilesStepEachTic?.Invoke() == true;
        int steps = stepped ? Math.Max((int)session.Tics, 1) : 1;
        int speed = (int)(ob.Speed * (stepped ? 1 : session.Tics));
        int dx = MathUtils.FixedMul(speed, TrigTables.CosTable[ob.Angle]);
        int dy = -MathUtils.FixedMul(speed, TrigTables.SinTable[ob.Angle]);

        Entities.Actors.Actor? victim = null;
        bool blocked = false, onSolidThing = false;
        for (int step = 0; step < steps; step++)
        {
            ob.X += dx;
            ob.Y += dy;
            ob.TileX = (byte)(ob.X >> MapConstants.TileShift);
            ob.TileY = (byte)(ob.Y >> MapConstants.TileShift);
            if (!stepped)
            {
                blocked = !hooks.ProjectileTryMove(ob);
                break;
            }

            // the first tile its box touches that stops it: a solid thing's (a shootable one takes
            // the hit, any other, a broken canister, it just bursts on), or a wall's
            (var thing, blocked) = StepStop(ob, story);
            if (thing != null)
            {
                if (thing.RuntimeFlags.Has(ObjFlags.Shootable))
                    victim = thing;
                else
                    onSolidThing = true;
                break;
            }
            if (blocked || (victim = story == map.Story ? RivalHitBy(ob) : null) != null)
                break;
        }

        var options = args.Skip(2).Select(a => a.Trim()).ToList();
        if (blocked && options.Any(a => a.Equals("bounce", StringComparison.OrdinalIgnoreCase)))
        {
            Bounce(ob, dx, dy);
            return;
        }
        if (!blocked && !stepped)
        {
            // the player's side's (factions.yaml) it flies past: no friendly fire. So it does a
            // NOTSOLID thing (Blake Stone's hanging turrets, electro-spheres, an armed detonator:
            // bstone's projectiles stopped only on FL_SOLID actors), which its blast can still catch
            victim = (Entities.Actors.Actor?)map.ShootableActorsNear(ob.X, ob.Y, GameConstants.ProjectileSize / 2)
                .FirstOrDefault(a => !ReferenceEquals(a, ob.Shooter) && !factions.IsAlly(ob, a) && map.StoryOf(a) == story
                    && !a.HasFlag("NOTSOLID"))
                ?? (story == map.Story ? RivalHitBy(ob) : null);
        }
        if (!blocked && !onSolidThing && victim == null)
        {
            // `missile.range: N` (bstone's grenade): flown N tiles from the thrower's tile (either
            // way, FireMissile keeps it in Temp1 and Temp2), it goes to its Expire state (else Death)
            if (ob.PropertyInt("missile.range", 0) is > 0 and var range
                && Math.Max(Math.Abs(ob.TileX - ob.Temp1), Math.Abs(ob.TileY - ob.Temp2)) >= range)
                Detonate(ob, ob.ResolvedStates.ContainsKey("Expire") ? "Expire" : "Death");
            return;
        }

        int min = args.Length > 0 && int.TryParse(args[0], out var a0) ? a0 : 0;
        int max = args.Length > 1 && int.TryParse(args[1], out var a1) ? a1 : min;
        bool modulo = options.Any(a => a.Equals("modulo", StringComparison.OrdinalIgnoreCase));
        int Roll() => DamageRoll(min, max, modulo);
        if (victim != null)
        {
            int damage = Roll();
            if (damage > 0)
            {
                using var _ = ActAsShooter(ob);
                HurtByMissile(victim, attacks.PlayerDamage(damage), ob);
            }
        }
        else if (onSolidThing)
            HitSolid(ob);
        else
        {
            // a wall: a destructible one its damage type hurts takes it (rolled only then)
            using (ActAsShooter(ob))
                hooks.MissileHitWall?.Invoke(ob, () => (int)attacks.PlayerDamage(Roll()));
            HitSolid(ob);

            // It bursts where it was, in front of the wall: one faster than its box is wide (a
            // flame) can have moved its middle into the wall's tile, and a burst drawn there sat
            // in the wall, or (in the map's edge) had the sprites read off the map. One flying a
            // tic at a time stays where its box met the wall, even with its middle in the wall (as
            // bstone's: its blast then goes off in the wall, which does nothing), unless it's off
            // the map
            if (!stepped || !map.InMap(ob.TileX, ob.TileY))
                StepBack(ob, dx, dy);
        }

        Detonate(ob);
    }

    /// <summary>
    /// A damage roll of min to max from one random number: scaled across the range (Wolf3D's
    /// way), or with modulo its remainder by the range's size (bstone's 40 + (US_RndT() &amp; 0x7F)
    /// for a range of 128)
    /// </summary>
    internal int DamageRoll(int min, int max, bool modulo) =>
        max <= min ? min
        : modulo ? min + session.Random.RndT() % (max - min + 1)
        : min + session.Random.RndT() * (max - min + 1) / 256;

    /// <summary>
    /// What stops a missile flying a tic at a time in this tic's step: the first tile its box
    /// touches, row by row, holding a solid thing (not its thrower's or its side's), or a wall,
    /// door or solid static (a static only once its middle's in that tile), as bstone's
    /// ProjectileTryMove. Off the player's story, things first and then the walls.
    /// </summary>
    private (Entities.Actors.Monster? Thing, bool Blocked) StepStop(Entities.Actors.Actor ob, int story)
    {
        if (story != map.Story || hooks.TileStopsMissile == null)
            return SolidThingHit(ob, story) is { } hit ? (hit, false) : (null, !hooks.ProjectileTryMove(ob));

        const int PROJSIZE = GameConstants.ProjSize;
        int xl = (ob.X - PROJSIZE) >> MapConstants.TileShift, yl = (ob.Y - PROJSIZE) >> MapConstants.TileShift;
        int xh = (ob.X + PROJSIZE) >> MapConstants.TileShift, yh = (ob.Y + PROJSIZE) >> MapConstants.TileShift;
        for (int y = yl; y <= yh; y++)
            for (int x = xl; x <= xh; x++)
            {
                if (!map.InMap(x, y))
                    return (null, true);
                if (map.ActorAt[x, y] is ActorMark { Who: var who })
                {
                    if (IsSolidRival(ob, who))
                        return (who, false);
                }
                else if (hooks.TileStopsMissile(ob, x, y))
                    return (null, true);
            }
        return (null, false);
    }

    // A thing a missile stops on: solid, not its thrower or one of the thrower's side
    bool IsSolidRival(Entities.Actors.Actor ob, Entities.Actors.Monster who) =>
        !ReferenceEquals(who, ob.Shooter) && !who.IsRemoved && MapManager.IsSolidActor(who) && !factions.IsAlly(ob, who);

    /// <summary>
    /// The solid thing (not the missile's thrower, nor one of its side) holding a tile the
    /// missile's box (ProjSize either way) touches, on the story it flies in, if any: bstone's
    /// ProjectileTryMove, which goes by the tiles actors hold (actorat), not by how near they are
    /// </summary>
    internal Entities.Actors.Monster? SolidThingHit(Entities.Actors.Actor ob, int story)
    {
        const int PROJSIZE = GameConstants.ProjSize;
        int xl = (ob.X - PROJSIZE) >> MapConstants.TileShift, yl = (ob.Y - PROJSIZE) >> MapConstants.TileShift;
        int xh = (ob.X + PROJSIZE) >> MapConstants.TileShift, yh = (ob.Y + PROJSIZE) >> MapConstants.TileShift;
        for (int y = yl; y <= yh; y++)
            for (int x = xl; x <= xh; x++)
                if (map.InMap(x, y) && map.ActorOn(x, y, story) is ActorMark { Who: var who } && IsSolidRival(ob, who))
                    return who;
        return null;
    }

    /// <summary>
    /// What a missile stopped by something solid does to it besides any damage. A thing in its box
    /// whose `struckby` names the missile's class goes to its Struck state, unless it's on a
    /// Struck... state already (Planet Strike's arc barriers flickering out when the anti-plasma
    /// cannon hits them: bstone's DamageActor, arc_barrierobj). With the missile's
    /// `missile.blastdoor: Class`, a door it flew into that's at most half open, unlocked and not
    /// one-way is blown open for good, with one of the class put in it (bstone's TryBlastDoor from
    /// the cannon's shot).
    /// </summary>
    internal void HitSolid(Entities.Actors.Actor ob)
    {
        const int PROJSIZE = GameConstants.ProjSize;
        int xl = (ob.X - PROJSIZE) >> MapConstants.TileShift, xh = (ob.X + PROJSIZE) >> MapConstants.TileShift;
        int yl = (ob.Y - PROJSIZE) >> MapConstants.TileShift, yh = (ob.Y + PROJSIZE) >> MapConstants.TileShift;
        string? effect = ob.Properties.TryGetValue("missile.blastdoor", out var e) ? e?.ToString() : null;
        bool onPlayersStory = ob.Story == 0 || MapManager.StoryAtHeight(map.MiddleHeight(ob)) == map.Story;

        for (int x = xl; x <= xh; x++)
            for (int y = yl; y <= yh; y++)
            {
                if (!map.InMap(x, y))
                    continue;

                if (!string.IsNullOrEmpty(effect) && onPlayersStory && (map.TileMap[x, y] & GameConstants.BitDoor) != 0)
                {
                    int door = map.TileMap[x, y] & ~GameConstants.BitDoor;
                    if (door < doors.LastDoorObj && doors.BlastDoor(door))
                        map.SpawnThing(x, y, new Assets.MapActorTranslation { Class = effect }, countKill: false);
                }

                foreach (var thing in map.GetActors().Where(a => !a.IsRemoved && a.TileX == x && a.TileY == y && IsStruckBy(a, ob)).ToList())
                    thing.SetState("Struck");
            }
    }

    // Whether a missile sets a thing off (its `struckby` names the missile's class) and it can be
    static bool IsStruckBy(Entities.Actors.Actor thing, Entities.Actors.Actor missile) =>
        thing.Properties.TryGetValue("struckby", out var by) && string.Equals(by?.ToString(), missile.Name, StringComparison.OrdinalIgnoreCase)
        && thing.ResolvedStates.ContainsKey("Struck")
        && thing.CurrentState?.StateName?.StartsWith("Struck", StringComparison.Ordinal) != true;

    /// <summary>A missile that's just moved dx, dy goes back to where it was</summary>
    internal static void StepBack(Entities.Actors.Actor ob, int dx, int dy)
    {
        ob.X -= dx;
        ob.Y -= dy;
        ob.TileX = (byte)(ob.X >> MapConstants.TileShift);
        ob.TileY = (byte)(ob.Y >> MapConstants.TileShift);
    }

    /// <summary>
    /// A missile that's just moved dx, dy into a wall goes back to where it was and turns off it:
    /// its x reversed if only moving along x is blocked, its y if only y, both in a corner (as the
    /// original's grenade did, trying each way on its own). It slows to half, with its bouncesound.
    /// </summary>
    internal void Bounce(Entities.Actors.Actor ob, int dx, int dy)
    {
        const int ANGLES = GameConstants.Angles;
        ob.X -= dx;
        ob.Y -= dy;

        ob.X += dx;
        bool xClear = hooks.ProjectileTryMove(ob);
        ob.X -= dx;
        ob.Y += dy;
        bool yClear = hooks.ProjectileTryMove(ob);
        ob.Y -= dy;
        ob.TileX = (byte)(ob.X >> MapConstants.TileShift);
        ob.TileY = (byte)(ob.Y >> MapConstants.TileShift);

        ob.Angle = (short)(BounceAngle(ob.Angle, xClear, yClear) % ANGLES);
        ob.Speed /= 2;
        if (ob.Properties.TryGetValue("bouncesound", out var sound) && sound is string name && name.Length > 0)
            hooks.PlaySoundAt(name, ob);
    }

    /// <summary>
    /// The angle (degrees, 0 east, 90 north) a missile turns to off a wall: x reversed if moving
    /// along y alone was clear, y reversed if along x alone was, straight back otherwise
    /// </summary>
    internal static int BounceAngle(int angle, bool xClear, bool yClear)
    {
        const int ANGLES = GameConstants.Angles;
        int turned = (xClear, yClear) switch
        {
            (false, true) => 180 - angle,       // a wall across x: x reversed
            (true, false) => -angle,            // a wall across y: y reversed
            _ => angle + 180,                   // a corner, or nothing clear: straight back
        };
        return (turned % ANGLES + ANGLES) % ANGLES;
    }

    // In deathmatch, another living player a player's missile has flown into (as an enemy's
    // projectile hits a player: within ProjectileSize), else null. Co-op missiles fly through.
    internal Entities.Actors.PlayerPawn? RivalHitBy(Entities.Actors.Actor ob) =>
        !session.IsVersus || ob.Shooter is not Entities.Actors.PlayerPawn { State: { } shooter } ? null
        : map.Players.FirstOrDefault(pawn => session.AreRivals(shooter, pawn.State) && pawn.State.Health > 0
            && Math.Abs((long)pawn.X - ob.X) < GameConstants.ProjectileSize && Math.Abs((long)pawn.Y - ob.Y) < GameConstants.ProjectileSize);

    /// <summary>
    /// Makes the player who fired a missile the acting player while it does its damage, so the
    /// points, kills and their class's damage factor are theirs whichever machine runs it (with
    /// others, the acting player outside their own think is just this machine's). No change for
    /// a missile no player fired.
    /// </summary>
    internal GameSession.ActingScope ActAsShooter(Entities.Actors.Actor ob) =>
        session.ActAs(ob.Shooter is Entities.Actors.PlayerPawn { State: { } shooter } ? shooter : session.PlayerState);

    // A missile's (or its blast's) damage landing: on an enemy, or a player (deathmatch rivals,
    // or someone caught in a blast), with the missile as the attacker (frags go to its Shooter)
    internal void HurtByMissile(Entities.Actors.Actor victim, uint damage, Entities.Actors.Actor missile)
    {
        if (victim is Entities.Actors.PlayerPawn pawn)
            hooks.HurtPlayer(pawn, (int)damage, missile);
        else if (victim is Entities.Actors.Monster monster)
            monster.Damage(damage, missile);
    }

    /// <summary>Sends a missile to its Death state, or another (with its deathsound), or takes it away if it has no such state</summary>
    internal void Detonate(Entities.Actors.Actor ob, string state = "Death")
    {
        if (!ob.ResolvedStates.ContainsKey(state))
        {
            map.MarkForRemoval(ob);
            return;
        }
        if (ob.Properties.TryGetValue("deathsound", out var sound) && sound is string name)
            hooks.PlaySoundAt(name, ob);
        ob.SetState(state);
    }

    /// <summary>
    /// A_Explode(min, max[, radius[, "hurtplayer"][, "attack"][, "falloff"][, "playermax:N"]]): a blast
    /// spreading from the actor's tile through open floor (not walls or shut doors) up to radius
    /// tiles away (default 2): each shootable thing in it takes min..max, rolled once (not one
    /// with `blast.immune`). With
    /// hurtplayer the players take it too, if standing in it: from a player's missile, the one
    /// who fired it (and in deathmatch everyone else; co-op has no friendly fire). A thing whose
    /// `monster.blastedby` names the actor's class breaks (goes to its Death state), and a thing
    /// with `blast.becomes` within a tile of it becomes that class (BreakThingsNear).
    /// With falloff it reaches radius tiles straight out from the actor rather than tile by tile,
    /// and weakens with the distance as Midnight Assault's SplashDamage did: the roll within a
    /// tile, a quarter of it two tiles out, a ninth at three. playermax:N caps what a player takes
    /// of it (the original's quarter of the most). A player takes the skill's blast-damage-taken
    /// share of it (Blake Stone's Novice: none), unless the blast is an "attack" (the floating
    /// bomb's, bstone's ExplodeRadius exception); damage-taken applies after, as to any hurt.
    /// game-info blasts.player-damage puts a set amount in place of the blast's own for the
    /// players (Blake Stone's EXPLODE_DAMAGE 20), and a thing with `blast.damage` takes that
    /// instead (bstone's floating bombs and transports: 500, so blasts set them off in a chain).
    /// game-info blasts.flash spawns its class on each thing the blast hurts (bstone's SpawnFlash),
    /// not on a cloaked one or one with `blast.noflash`. With "noise" the blast alerts enemies as a
    /// shot does, even when it hurts nothing or goes off in a wall (bstone's MakeAlertNoise after
    /// an explosion's ExplodeRadius). With "modulo" the damage is min plus a random number's
    /// remainder by the range's size (bstone's 50 + (US_RndT() &amp; 0x7f)), as A_Missile's.
    /// </summary>
    /// <summary>The damage type a blast deals when its source gives none (A_Explode)</summary>
    internal const string BlastDamageType = "Blast";

    internal void Explode(Entities.Actors.Actor ob, string[] args)
    {
        int min = args.Length > 0 && int.TryParse(args[0], out var a0) ? a0 : 0;
        int max = args.Length > 1 && int.TryParse(args[1], out var a1) ? a1 : min;
        int radius = args.Length > 2 && int.TryParse(args[2], out var a2) ? Math.Max(a2, 0) : 2;
        var options = args.Skip(3).Select(a => a.Trim()).ToList();
        bool hurtPlayer = options.Any(a => a.Equals("hurtplayer", StringComparison.OrdinalIgnoreCase));
        bool falloff = options.Any(a => a.Equals("falloff", StringComparison.OrdinalIgnoreCase));
        double playerShare = options.Any(a => a.Equals("attack", StringComparison.OrdinalIgnoreCase)) ? 1
            : Math.Max(hooks.SkillBlastDamageTaken?.Invoke() ?? 1, 0);
        int playerMax = options.Select(a => a.StartsWith("playermax:", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(a["playermax:".Length..], out var cap) ? cap : -1).FirstOrDefault(cap => cap >= 0, int.MaxValue);
        int damage = DamageRoll(min, max, options.Any(a => a.Equals("modulo", StringComparison.OrdinalIgnoreCase)));

        // "noise": heard whatever it reaches, even going off in a wall (bstone's explosions call
        // MakeAlertNoise after ExplodeRadius, which gives up on a blast in a wall)
        if (options.Any(a => a.Equals("noise", StringComparison.OrdinalIgnoreCase)))
            session.MadeNoise = true;

        // The story the blast goes off in: it spreads across that story's floor (the player's: as
        // ever), and reaches things on other stories along a clear line, a story up or down
        // counting as a tile (BlastAcrossStories)
        int band = ob.Story == 0 ? map.Story : MapManager.StoryAtHeight(map.MiddleHeight(ob));
        bool Solid(int x, int y) => band == map.Story ? IsSolidForBlast(x, y) : map.StorySolid(x, y, band);

        // What a thing standing where it does takes of the blast (0 for out of its reach)
        int DamageTo(Entities.Actors.Actor target) => falloff
            ? BlastFalloffAt(damage, radius, ob.X, ob.Y, target.X, target.Y, map.StoryOf(target) - band) : damage;

        // What a player in reach takes: blasts.player-damage in place of the blast's own when set
        // (bstone's ExplodeFill: TakeDamage(EXPLODE_DAMAGE) whatever the blast), capped by
        // playermax, then the skill's share
        int playerDamage = Math.Max(hooks.BlastPlayerDamage?.Invoke() ?? 0, 0);
        int PlayerHit(Entities.Actors.PlayerPawn pawn) => DamageTo(pawn) is > 0 and var reach
            ? (int)(Math.Min(playerDamage > 0 ? playerDamage : reach, playerMax) * playerShare) : 0;

        // One going off in a wall does nothing; with blasts.through-moving-doors (bstone's
        // ExplodeRadius, which gave up on any tile its tilemap held) nor does one on a door's tile,
        // open or not
        int cx = ob.TileX, cy = ob.TileY;
        if (Solid(cx, cy) || band == map.Story && hooks.BlastsThroughMovingDoors?.Invoke() == true
            && map.InMap(cx, cy) && (map.TileMap[cx, cy] & GameConstants.BitDoor) != 0)
            return;

        BreakThingsNear(ob, cx, cy, band);

        var shooter = ob.Shooter as Entities.Actors.PlayerPawn;
        var blasted = !hurtPlayer ? []
            : map.Players.Where(pawn => (session.GameMode == GameMode.Single || pawn.State.Health > 0) && (shooter == null
                || ReferenceEquals(pawn, shooter) || session.AreRivals(shooter.State, pawn.State))).ToList();
        using var _ = ActAsShooter(ob);

        // With blasts.through-moving-doors, as bstone's ExplodeFill: tile by tile depth first (east,
        // west, south, north), on each the player if they're in it, else the one thing on it the
        // tile holds (actorat). Else breadth first, everything shootable on each tile, the players too
        bool bstoneFill = band == map.Story && hooks.BlastsThroughMovingDoors?.Invoke() == true;
        var seen = new HashSet<(int, int)> { (cx, cy) };
        var walls = new List<(int X, int Y)>();     // the walls it reaches, each hit once it's spread
        var wallSeen = new HashSet<(int, int)>();
        (int X, int Y)[] ways = [(1, 0), (-1, 0), (0, 1), (0, -1)];

        // whether the blast spreads on to a tile next to one it's reached (a wall it reaches is kept)
        bool SpreadsTo(int nx, int ny)
        {
            if (Math.Abs(nx - cx) > radius || Math.Abs(ny - cy) > radius || !map.InMap(nx, ny))
                return false;
            if (!Solid(nx, ny))
                return true;
            if (band == map.Story && map.ActorAt[nx, ny] is Wall && wallSeen.Add((nx, ny)))
                walls.Add((nx, ny));
            return false;
        }

        if (bstoneFill)
        {
            void Fill(int x, int y)
            {
                HitTile(x, y);
                foreach (var (dx, dy) in ways)
                    if (!seen.Contains((x + dx, y + dy)) && SpreadsTo(x + dx, y + dy))
                    {
                        seen.Add((x + dx, y + dy));
                        Fill(x + dx, y + dy);
                    }
            }
            Fill(cx, cy);
        }
        else
        {
            var open = new Queue<(int X, int Y)>();
            open.Enqueue((cx, cy));
            while (open.Count > 0)
            {
                var (x, y) = open.Dequeue();
                HitTile(x, y);
                foreach (var (dx, dy) in ways)
                    if (!seen.Contains((x + dx, y + dy)) && SpreadsTo(x + dx, y + dy))
                    {
                        seen.Add((x + dx, y + dy));
                        open.Enqueue((x + dx, y + dy));
                    }
            }
        }

        // What the blast does on a tile it reaches
        void HitTile(int x, int y)
        {
            // a player's blast leaves their side's be (no friendly fire). A blast whose source
            // gives no damagetype deals Blast, for a Death.Blast state (Planet Strike's detonator,
            // set off by another's blast a moment later)
            var inTile = blasted.Where(p => p.TileX == x && p.TileY == y && band == map.Story).ToList();
            List<Entities.Actors.Monster> targets = !bstoneFill ? map.ShootableActorsAt(x, y).Where(t => map.StoryOf(t) == band).ToList()
                : inTile.Count == 0 && map.ActorAt[x, y] is ActorMark { Who: { IsRemoved: false } who }
                    && who.RuntimeFlags.Has(ObjFlags.Shootable) ? [who] : [];
            foreach (var target in targets)
                if (!ReferenceEquals(target, ob) && !(shooter != null && factions.IsAlly(shooter, target))
                    && DamageTo(target) is > 0 and var hit)
                    BlastHit(target, hit);

            foreach (var pawn in inTile)
                if (PlayerHit(pawn) is > 0 and var hit)
                    HurtByMissile(pawn, shooter != null ? attacks.PlayerDamage(hit) : (uint)hit, ob);

            // `monster.blastedby: Class`: only a blast from that class breaks it (Planet Strike's
            // security cube, by the fission detonator): it goes to its Death state
            foreach (var target in map.GetActors().Where(a => !a.IsRemoved && a.TileX == x && a.TileY == y
                && a.Properties.TryGetValue("monster.blastedby", out var by) && string.Equals(by?.ToString(), ob.Name, StringComparison.OrdinalIgnoreCase)
                && a.CurrentState?.StateName != "Death").ToList())
                target.SetState("Death");
        }

        // Things on the other stories (the players too, off the blast's), along a clear line
        if (band != map.Story || map.AnyEnemyOffStory())
        {
            double height = map.MiddleHeight(ob);
            bool Reaches(Entities.Actors.Actor target) =>
                map.StoryOf(target) != band && Math.Abs(map.StoryOf(target) - band) <= radius
                && Math.Abs(target.TileX - cx) <= radius && Math.Abs(target.TileY - cy) <= radius
                && hooks.ClearLine3D?.Invoke(ob.X, ob.Y, height, target.X, target.Y, map.MiddleHeight(target)) == true;

            foreach (var target in map.ShootableActorsNear(ob.X, ob.Y, (long)radius << MapConstants.TileShift).Where(Reaches).ToList())
                if (!ReferenceEquals(target, ob) && !(shooter != null && factions.IsAlly(shooter, target))
                    && DamageTo(target) is > 0 and var hit)
                    BlastHit(target, hit);
            foreach (var pawn in blasted.Where(Reaches))
                if (PlayerHit(pawn) is > 0 and var hit)
                    HurtByMissile(pawn, shooter != null ? attacks.PlayerDamage(hit) : (uint)hit, ob);
        }

        // A blast's damage on something shootable. A blast whose source gives no damagetype deals
        // Blast, for a Death.Blast state (Planet Strike's detonator, set off by another's blast a
        // moment later)
        void BlastHit(Entities.Actors.Monster target, int hit)
        {
            // `blast.immune`: blasts don't hurt it at all (bstone's hanging turrets, "not effected
            // by concussion weapons")
            if (target.PropertyBool("blast.immune"))
                return;
            // game-info blasts.flash: a small burst where it stands (bstone's SpawnFlash), not on a
            // cloaked one (Planet Strike's) or one with blast.noflash (bstone's floating bombs,
            // transports and armed detonators, which ExplodeFill deals with apart)
            // Its first 0-tic frames run there and then, so the random numbers it draws (its
            // spawn.rolls, an A_AnimDelay) come in the blast, before the damage, as bstone's
            if (hooks.BlastFlash?.Invoke() is { Length: > 0 } flash && ShowsBlastFlash(target)
                && map.SpawnAtActor(flash, target) is { CurrentState: { TicTime: 0 } first } spawned)
                spawned.SetState(first);
            bool typed = target.BlowType == null && !ob.Properties.ContainsKey("damagetype");
            if (typed)
                target.BlowType = BlastDamageType;
            // its knockback (Monster.Knockback.cs) weakens with distance as its damage does
            int knockback = ob.PropertyInt("knockback", 0);
            if (knockback > 0 && damage > 0)
                target.BlowKnockback = (int)((long)knockback * Math.Min(hit, damage) / damage);
            // `blast.damage`: it takes that much from any blast, whatever the blast deals (bstone's
            // ExplodeFill gives floating bombs and transports 500, so they go off in a chain)
            int fixedHit = target.PropertyInt("blast.damage", 0);
            try
            {
                target.Damage(fixedHit > 0 ? (uint)fixedHit : shooter != null ? attacks.PlayerDamage(hit) : (uint)hit, ob);
            }
            finally
            {
                if (typed)
                    target.BlowType = null;
                target.BlowKnockback = null;
            }
        }

        // the walls round it: a destructible one its damage type hurts takes it (with falloff, as
        // much as something at the wall's middle would)
        if (hooks.BlastHitWall != null)
            foreach (var (x, y) in walls)
            {
                int wx = (x << MapConstants.TileShift) + (int)MapConstants.TileGlobal / 2, wy = (y << MapConstants.TileShift) + (int)MapConstants.TileGlobal / 2;
                hooks.BlastHitWall(ob, x, y, () =>
                {
                    int hit = falloff ? BlastFalloffAt(damage, radius, ob.X, ob.Y, wx, wy) : damage;
                    return shooter != null ? (int)attacks.PlayerDamage(hit) : hit;
                });
            }
    }

    /// <summary>
    /// Whether game-info blasts.flash shows on a thing a blast hurts: not on a cloaked one (bstone
    /// skips Planet Strike's FL2_CLOAKED) or one with `blast.noflash` (the floating bombs,
    /// transports and armed detonators bstone's ExplodeFill deals with apart)
    /// </summary>
    internal static bool ShowsBlastFlash(Entities.Actors.Monster target) =>
        !target.Cloaked && !target.PropertyBool("blast.noflash");

    /// <summary>
    /// `blast.becomes: Class`: a thing on a tile next to a blast's (or on it), walls between or
    /// not, becomes one of that class there (bstone's ExplodeStatics: Planet Strike's charge
    /// packs going up, whose own blast sets off the next ones)
    /// </summary>
    private void BreakThingsNear(Entities.Actors.Actor ob, int cx, int cy, int band)
    {
        var broken = map.GetActors().Where(a => !a.IsRemoved && !ReferenceEquals(a, ob)
            && Math.Abs(a.TileX - cx) <= 1 && Math.Abs(a.TileY - cy) <= 1 && map.StoryOf(a) == band
            && BlastBecomes(a) != null).ToList();
        foreach (var thing in broken)
            map.ReplaceActor(thing, BlastBecomes(thing)!);
    }

    /// <summary>The class a thing becomes when a blast breaks it (`blast.becomes`), or null</summary>
    internal static string? BlastBecomes(Entities.Actors.Actor thing) =>
        thing.Properties.TryGetValue("blast.becomes", out var becomes) && becomes?.ToString() is { Length: > 0 } className
            ? className : null;

    /// <summary>
    /// A falloff blast's damage to a thing (Midnight Assault's SplashDamage): all of it within a
    /// tile, then divided by the square of the distance in tiles; nothing radius tiles away or more
    /// </summary>
    internal static int BlastFalloff(int damage, int radius, Entities.Actors.Actor blast, Entities.Actors.Actor target) =>
        BlastFalloffAt(damage, radius, blast.X, blast.Y, target.X, target.Y);

    /// <summary>The same, from a blast at one point (global units) to something at another</summary>
    /// <param name="stories">How many stories up (or down) from the blast the target is: each a tile further off</param>
    internal static int BlastFalloffAt(int damage, int radius, long blastX, long blastY, long targetX, long targetY, int stories = 0)
    {
        double dx = (double)targetX - blastX, dy = (double)targetY - blastY;
        double across = Math.Sqrt(dx * dx + dy * dy) / MapConstants.TileGlobal;
        double tiles = Math.Sqrt(across * across + (double)stories * stories);
        if (tiles >= radius)
            return 0;
        return tiles <= 1 ? damage : (int)(damage / (tiles * tiles));
    }

    // A wall, a moving pushwall or a door that isn't open stops a blast; with game-info
    // blasts.through-moving-doors only a shut door does (bstone's ExplodeFill: action != dr_closed)
    internal bool IsSolidForBlast(int x, int y) => map.ActorAt[x, y] switch
    {
        Wall => true,
        Door door => door.DoorNumber < 0 || doors.DoorObjList[door.DoorNumber].Action switch
        {
            DoorAction.Open => false,
            DoorAction.Closed => true,
            _ => hooks.BlastsThroughMovingDoors?.Invoke() != true,
        },
        _ => map.TileMap[x, y] != 0 && (map.TileMap[x, y] & GameConstants.BitDoor) == 0,
    };

    /// <summary>A_BlockTile: the actor's tile blocks movement, as a solid thing's does</summary>
    internal void BlockTile(Entities.Actors.Actor ob)
    {
        var grid = map.GridOf(ob);      // on its own story
        if (grid[ob.TileX, ob.TileY] == null)
            grid[ob.TileX, ob.TileY] = new TileBlocker();
    }

    /// <summary>A_UnblockTile: the actor's tile no longer blocks (if a solid thing was all that blocked it)</summary>
    internal void UnblockTile(Entities.Actors.Actor ob)
    {
        var grid = map.GridOf(ob);
        if (grid[ob.TileX, ob.TileY] is BlockingActor and not WallSpriteBlocker)
            grid[ob.TileX, ob.TileY] = null;
    }

    /// <summary>
    /// A_ShockNearby(damage, distance, chance[, "sound"[, pertic]]): a think for something that
    /// zaps the player within distance tiles of it (each way): each time it's run (each tic of
    /// the frame with pertic 1), a chance in 256 of a shock for damage, with the sound from where
    /// it is.
    /// </summary>
    internal void ShockNearby(Entities.Actors.Actor ob, string[] args)
    {
        // As the original's DoActor: a think only runs for something that's been on screen or
        // whose area joins the player's (the DOS games' T_SmartThought; bstone runs it always)
        var areaByPlayer = session.Areas.AreaByPlayer;      // one for each of the level's areas
        if (ob.Active == ActiveType.No && ob.AreaNumber < areaByPlayer.Length && areaByPlayer[ob.AreaNumber] == 0)
            return;
        // Aliens of Gold ran T_SmartThought as the action of a 1-tic state, so once for every tic
        // of the frame; Planet Strike as its think, once a frame. Demos rely on the count
        int times = args.Length > 4 && args[4] == "1" ? Math.Max(1, (int)session.Tics) : 1;
        for (int i = 0; i < times; i++)
            ShockOnce(ob, args);
    }

    private void ShockOnce(Entities.Actors.Actor ob, string[] args)
    {
        int damage = args.Length > 0 && int.TryParse(args[0], out var d) ? d : 0;
        double distance = args.Length > 1 && double.TryParse(args[1], System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 1;
        int chance = args.Length > 2 && int.TryParse(args[2], out var c) ? c : 16;
        // The roll comes first, wherever the player is
        if (damage <= 0 || session.Random.RndT() >= chance || session.PlayState == PlayState.Died)
            return;

        var player = session.Player;
        long reach = (long)(distance * MapConstants.TileGlobal);
        if (Math.Abs(player.X - ob.X) > reach || Math.Abs(player.Y - ob.Y) > reach)
            return;

        if (args.Length > 3 && !string.IsNullOrEmpty(args[3]))
            hooks.PlaySoundAt(args[3], ob);
        stats.TakeDamage(damage, ob);
    }
}
