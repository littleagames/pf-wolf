using PFWolf.Constants;
using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/*
=============================================================================

                                  VEHICLES

Something the player rides (Midnight Assault's boat, wl_agent.c EnterBoat and ExitBoat; a car,
a tank). Using the thing runs its Use state's A_Board(["sound"][, "message"]): the thing goes,
and the player is on its tile facing the way they used it from, riding it. Riding, they turn as
usual but don't walk or strafe: forward raises its speed by `vehicle.accel` a tic, back lowers
it by `vehicle.brake`, up to `vehicle.maxspeed` (global units a tic), and it carries them the
way they face. With a `vehicle.reverse` top speed, back goes on into reverse once it's stopped
(and forward brakes out of it); `vehicle.drag` slows it with neither pressed (else it holds its
speed). Running into a wall stops it. The HUD's power meter shows the throttle.

One with `vehicle.movement: walk` (a mech) walks instead, as the player does on foot: it answers
the controls at once, with no speed to build up or lose, at half its top speed unless they run,
and strafes. `vehicle.maxspeed` is its run ahead, `vehicle.reverse` its run back (two thirds of
that when left out, as on foot) and `vehicle.strafespeed` its run sideways (as fast as ahead when
left out). Its RideSee state is its steps: their sound, and an A_Quake(..., "own") that only its
rider feels. `vehicle.eyeheight` is how high they look out from, in any vehicle; the view eases
up to it and back down (Gameplay/Crouching.cs). `vehicle.eyebob` dips it
with each of those steps (Gameplay/ViewBob.cs).

It can't go onto a dock (an object-plane thing whose class has `docktile: true`); use beside one
gets them off onto it -- the one ahead first, then the sides, then behind -- with the thing put
back where they were, its `vehicle.exitmessage` and `vehicle.exitsound`. With
`vehicle.exitanywhere`, any open tile beside them will do as well (the sides first, then behind,
then ahead); with nowhere to get off, `vehicle.noexit` says so. Use facing a door works it
instead (Gameplay/PlayerUse.cs). Dying, or another level, ends the ride. `vehicle.exithint` is
the use hint while they can get off, and `vehicle.dockmessage` a message kept up then (for a
status bar with no use hint).

`vehicle.weapon` is a weapon in hand for as long as they ride (a tank's cannon): they can't
change it, and getting off gives back the one they had. `vehicle.damagetaken` is the share of a
hit the rider takes (Gameplay/PlayerStats.cs). `vehicle.crushdamage` hurts an enemy it runs into
at `vehicle.crushspeed` or faster (a quarter of its top speed by default), each one at most every
half second, with `vehicle.crushsound` -- and, in a game against each other, a rival player, as
the rider's own hit (a frag, if it kills).

The rider killed, the vehicle's wrecked: its `vehicle.wreck` class (a burning hulk) is put down
where they died, and in a game against each other or a Horde another of the vehicle's class comes
back on one of the map's spots for it after `vehicle.respawntics` (Gameplay/Deathmatch.cs). Others see a
rider as the vehicle, through its Ride states (Gameplay/PlayerBodies.cs).

Which way it faces shows when it's drawn from its sides (VAJPA1-A8): the one left behind when
they get out, and its wreck, face the nearest of the eight ways to where its rider faced; one
the map put down faces the thing's angles (and comes back so, Gameplay/Deathmatch.cs); and
getting into one that faces a way turns them to face it.

=============================================================================
*/

/// <param name="PlaySound">A sound the player makes</param>
/// <param name="ShowMessage">A message (a $NAME language key or the text)</param>
/// <param name="Settle">Settles the player's tile and area where they've been put (PlayerMovement.Thrust(0, 0))</param>
/// <param name="Respawn">Puts the vehicle's class back on a tile, facing so many degrees (MapManager.SpawnThing)</param>
/// <param name="Crush">Hurts an enemy the vehicle runs into, by so much (Monster.Damage, from the player)</param>
/// <param name="CrushPlayer">Hurts a rival player the vehicle runs into, by so much, as the rider's hit</param>
/// <param name="Wrecked">The rider's been killed in a vehicle of this class (Deathmatch.QueueVehicleRespawn)</param>
/// <param name="DrawnTurning">Whether a vehicle is drawn from more than one side (SpriteDrawing.HasDirectionalSprites)</param>
internal sealed record VehiclesHooks(Action<string> PlaySound, Action<string> ShowMessage, Action Settle, Action<int, int, string, int> Respawn,
    Action<Entities.Actors.Monster, int>? Crush = null,
    Action<Entities.Actors.PlayerPawn, int>? CrushPlayer = null,
    Action<string>? Wrecked = null,
    Func<Entities.Actors.Actor, bool>? DrawnTurning = null);

internal sealed class Vehicles(MapManager map, InventoryManager inventory, GameSession session, VehiclesHooks hooks,
    PlayerWeapons? weapons = null)
{
    // How long an enemy run into is spared another crush, in tics
    const int CrushWait = 35;

    // vehicle.maxspeed when it's left out
    const int DefaultMaxSpeed = 20 * (int)GameConstants.MoveScale;

    // Enemies and players just run into, and the tics until they can be again: by reference, as
    // actors are records whose value (and hash) changes as they're hurt and move
    readonly Dictionary<Entities.Actors.Actor, int> crushed = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether the acting player is riding something</summary>
    internal bool IsRiding => session.PlayerState.Vehicle != null;

    int Property(string name, int fallback) =>
        session.PlayerState.Vehicle is { } vehicle ? inventory.GetIntProperty(vehicle, name, fallback) : fallback;

    string? Text(string name) =>
        session.PlayerState.Vehicle is { } vehicle && inventory.GetStringProperty(vehicle, name) is { Length: > 0 } text ? text : null;

    bool Flag(string name) =>
        session.PlayerState.Vehicle is { } vehicle && inventory.GetProperty(vehicle, name) is { } value
        && (value is true || bool.TryParse(value.ToString(), out var b) && b);

    /// <summary>A_Board(["sound"][, "message"]): the player who used it rides it</summary>
    internal void Board(Entities.Actors.Actor thing, string[] args)
    {
        var playerstate = session.PlayerState;
        if (IsRiding || playerstate.Mount != null || playerstate.Pawn is not { } player)
            return;

        (playerstate.Vehicle, playerstate.VehicleMap, playerstate.VehicleSpeed, playerstate.VehicleThrottle) =
            (thing.Name, session.GameState.MapOn, 0, 0);
        // A vehicle drawn from its sides faces a way, and they get in facing it (others would
        // see it spin round otherwise); one seen only from the front, the way they used it from
        int facing = thing.Dir != ObjDir.NoDir && hooks.DrawnTurning?.Invoke(thing) == true
            ? GameConstants.DirAngle[(int)thing.Dir]
            : MountedWeapons.FacingAngle(PlayerMovement.FacingDir(player.Angle));
        int x = thing.TileX, y = thing.TileY;
        map.MarkForRemoval(thing);
        if (map.ActorAt[x, y] is BlockingActor)
            map.ActorAt[x, y] = null;
        player.SetPosition(x, y);
        player.Angle = (short)facing;
        hooks.Settle();
        TakeWeapon();
        if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            hooks.PlaySound(args[0].Trim());
        if (args.Length > 1 && !string.IsNullOrWhiteSpace(args[1]))
            hooks.ShowMessage(args[1].Trim());
    }

    // vehicle.weapon: in hand while they ride, the weapon they had kept to give back
    void TakeWeapon()
    {
        var playerstate = session.PlayerState;
        if (weapons == null || Text("vehicle.weapon") is not { } gun)
            return;
        if (inventory.FindClass(gun, "Weapon") == null)
        {
            Console.WriteLine($"vehicle.weapon: no weapon class {gun}.");
            return;
        }
        (playerstate.VehicleGun, playerstate.VehicleFrom) = (gun, playerstate.ChosenWeapon);
        inventory.Give(gun, 1);
        playerstate.Weapon = playerstate.ChosenWeapon = gun;
        playerstate.WeaponPower = 0;
        session.PlayerInput.SetHeld(ButtonType.Attack, true);   // no shot from a fire held as they got in
        weapons.DrawWeapon();
    }

    /// <summary>
    /// Riding, a tic's controls: forward raises the speed (or brakes out of reverse), back lowers
    /// it (and, with a reverse gear, goes on into reverse), neither lets drag slow it; returns how
    /// far it carries them this tic (global units), the way they face, or back for less than 0
    /// </summary>
    internal int Throttle(int controlY, uint tics)
    {
        var playerstate = session.PlayerState;
        int max = Math.Max(Property("vehicle.maxspeed", DefaultMaxSpeed), 1);
        int reverse = Math.Max(Property("vehicle.reverse", 0), 0);
        int accel = Property("vehicle.accel", 20) * (int)tics, brake = Property("vehicle.brake", 40) * (int)tics;
        int drag = Math.Max(Property("vehicle.drag", 0), 0) * (int)tics;
        int speed = playerstate.VehicleSpeed;
        if (controlY < 0)
            speed = speed < 0 ? Math.Min(speed + brake, 0) : speed + accel;
        else if (controlY > 0)
            speed = speed > 0 ? Math.Max(speed - brake, 0) : speed - accel;
        else if (drag > 0)
            speed = speed > 0 ? Math.Max(speed - drag, 0) : Math.Min(speed + drag, 0);
        playerstate.VehicleSpeed = speed = Math.Clamp(speed, -reverse, max);
        playerstate.VehicleThrottle = Math.Abs(speed) * 100 / (speed < 0 ? Math.Max(reverse, 1) : max);
        Crush(speed < 0 ? 180 : 0, Math.Abs(speed), tics);
        return speed * (int)tics;
    }

    /// <summary>
    /// Riding one that walks (vehicle.movement: walk), a tic's controls: how far it steps the way
    /// they face (back, below 0) and to their right (left, below 0), in global units; null for one
    /// with a throttle
    /// </summary>
    /// <param name="controlY">Forward (below 0) or back, RunMove a tic at a run</param>
    /// <param name="controlSide">Right, or left (below 0), the same</param>
    internal (int Ahead, int Right)? Walk(int controlY, int controlSide, uint tics)
    {
        if (!Walks)
            return null;

        int max = Math.Max(Property("vehicle.maxspeed", DefaultMaxSpeed), 1);
        int back = Math.Max(Property("vehicle.reverse", max * 2 / 3), 0);
        int side = Math.Max(Property("vehicle.strafespeed", max), 0);
        int full = GameConstants.RunMove * (int)tics;       // a mouse or a stick can ask for more
        int Step(int control, int speed) => (int)((long)speed * Math.Clamp(control, -full, full) / GameConstants.RunMove);
        int ahead = controlY < 0 ? Step(-controlY, max) : -Step(controlY, back), right = Step(controlSide, side);

        // What's in the way it's going, which needn't be the way they face, is trodden down
        int going = (int)Math.Round(Math.Atan2(-right, ahead) * 180 / Math.PI);
        Crush(going, tics == 0 ? 0 : (int)(Math.Sqrt((double)ahead * ahead + (double)right * right) / tics), tics);
        return (ahead, right);
    }

    // vehicle.movement: walk, else its throttle
    bool Walks => string.Equals(Text("vehicle.movement")?.Trim(), "walk", StringComparison.OrdinalIgnoreCase);

    /// <summary>The vehicle ran into something and couldn't move at all this tic: it stops dead</summary>
    internal void Stalled()
    {
        if (IsRiding)
            session.PlayerState.VehicleSpeed = session.PlayerState.VehicleThrottle = 0;
    }

    // vehicle.crushdamage: enemies just ahead the way it's going, at speed, are hurt. going is
    // that way from the way they face (degrees, to the left), speed how fast (global units a tic)
    void Crush(int going, int speed, uint tics)
    {
        foreach (var victim in crushed.Keys.ToList())
            if ((crushed[victim] -= (int)tics) <= 0)
                crushed.Remove(victim);

        int damage = Property("vehicle.crushdamage", 0);
        if (damage <= 0 || hooks.Crush == null || session.PlayerState.Pawn is not { } player)
            return;
        int max = Math.Max(Property("vehicle.maxspeed", DefaultMaxSpeed), 1);
        if (speed < Math.Max(Property("vehicle.crushspeed", max / 4), 1))
            return;

        // The way it's going (y runs south, angles north)
        double angle = (player.Angle + going) * Math.PI / 180;
        double ax = Math.Cos(angle), ay = -Math.Sin(angle);
        long reach = 0x10000 + (long)speed * tics + 0x800;
        bool Ahead(Entities.Actors.Actor victim)
        {
            long dx = victim.X - player.X, dy = victim.Y - player.Y;
            return Math.Abs(dx) <= reach && Math.Abs(dy) <= reach && dx * ax + dy * ay > 1;      // more than rounding: not right beside it
        }

        // Found first, then hurt: a death can drop things into the level's actors
        var victims = map.GetActors().OfType<Entities.Actors.Monster>().Where(monster =>
            !monster.IsRemoved && monster.RuntimeFlags.Has(ObjFlags.Shootable) && !crushed.ContainsKey(monster) && Ahead(monster)).ToList();
        // and, in a game against each other, rival players (no one on the rider's own team)
        var rivals = hooks.CrushPlayer == null ? []
            : map.Players.Where(pawn => pawn != player && pawn.State.Health > 0 && pawn.Active == ActiveType.Yes
                && session.AreRivals(player.State, pawn.State) && !crushed.ContainsKey(pawn) && Ahead(pawn)).ToList();
        foreach (var monster in victims)
        {
            crushed[monster] = CrushWait;
            if (Text("vehicle.crushsound") is { } sound)
                hooks.PlaySound(sound);
            hooks.Crush(monster, damage);
        }
        foreach (var pawn in rivals)
        {
            crushed[pawn] = CrushWait;
            if (Text("vehicle.crushsound") is { } sound)
                hooks.PlaySound(sound);
            hooks.CrushPlayer!(pawn, damage);
        }
    }

    /// <summary>
    /// Where the player would get off: the dock beside them -- ahead first, then the sides, then
    /// behind -- else, with vehicle.exitanywhere, the first open tile beside them -- the sides,
    /// behind, then ahead; null for nowhere
    /// </summary>
    internal (int X, int Y)? ExitBeside()
    {
        if (session.PlayerState.Pawn is not { } player)
            return null;
        var dir = PlayerMovement.FacingDir(player.Angle);
        var tiles = MountedWeapons.ExitTiles(player.TileX, player.TileY, dir).ToList();   // behind, sides, ahead
        foreach (var (x, y) in Enumerable.Reverse(tiles))
            if (map.IsDock(x, y))
                return (x, y);
        if (Flag("vehicle.exitanywhere"))
            foreach (var (x, y) in new[] { tiles[1], tiles[2], tiles[0], tiles[3] })
                if (MountedWeapons.IsOpen(map, x, y) && !map.BlocksPlayer(x, y))
                    return (x, y);
        return null;
    }

    /// <summary>
    /// Use while riding: off onto the dock (or open tile) beside them, the vehicle left where they
    /// were; true if they were riding (whether or not they could get off)
    /// </summary>
    internal bool TryLeave()
    {
        var playerstate = session.PlayerState;
        if (!IsRiding || playerstate.Pawn is not { } player)
            return false;
        if (ExitBeside() is not { } exit)
        {
            if (Text("vehicle.noexit") is { } noexit)
                hooks.ShowMessage(noexit);
            return true;
        }

        var (fromx, fromy) = (player.TileX, player.TileY);
        var dir = PlayerMovement.FacingDir(player.Angle);
        int parked = ParkedAngles(player.Angle);
        var vehicle = playerstate.Vehicle!;
        var (message, sound) = (Text("vehicle.exitmessage"), Text("vehicle.exitsound"));
        player.SetPosition(exit.X, exit.Y);
        player.Angle = (short)MountedWeapons.FacingAngle(dir);
        hooks.Settle();
        Clear();
        hooks.Respawn(fromx, fromy, vehicle, parked);
        if (sound != null)
            hooks.PlaySound(sound);
        if (message != null)
            hooks.ShowMessage(message);
        return true;
    }

    /// <summary>The use hint while riding: the vehicle's exithint where they can get off, else none</summary>
    internal string? Hint() => IsRiding && ExitBeside() != null ? Text("vehicle.exithint") : null;

    /// <summary>
    /// The message kept up while riding where they can get off (the vehicle's dockmessage: "Press
    /// Use to step onto the dock"), for a status bar with no use hint; else none
    /// </summary>
    internal string? DockMessage() => IsRiding && ExitBeside() != null ? Text("vehicle.dockmessage") : null;

    /// <summary>
    /// Each think: a ride ends with the player's death (the vehicle's wrecked) or another level;
    /// its weapon stays in hand
    /// </summary>
    internal void Tick()
    {
        var playerstate = session.PlayerState;
        if (IsRiding && playerstate.Health <= 0 && playerstate.VehicleMap == session.GameState.MapOn)
        {
            Wreck();
            Clear();
        }
        else if (IsRiding && (playerstate.Health <= 0 || playerstate.VehicleMap != session.GameState.MapOn))
            Clear();
        else if (IsRiding && playerstate.VehicleGun is { } gun && playerstate.Weapon != gun && inventory.Has(gun))
        {
            playerstate.Weapon = playerstate.ChosenWeapon = gun;
            weapons?.DrawWeapon();
        }
    }

    // The rider's been killed: the vehicle's wreck where they died, and another to come back
    void Wreck()
    {
        var vehicle = session.PlayerState.Vehicle!;
        if (Text("vehicle.wreck") is { } wreck && session.PlayerState.Pawn is { } player)
            hooks.Respawn(player.TileX, player.TileY, wreck, ParkedAngles(player.Angle));
        hooks.Wrecked?.Invoke(vehicle);
    }

    /// <summary>
    /// The way a vehicle left behind (got out of, or wrecked) faces: the nearest of the eight to
    /// the way its rider faced, in degrees (0 east, 90 north), as a map thing's angles
    /// </summary>
    internal static int ParkedAngles(int angle) =>
        ((angle % GameConstants.Angles + GameConstants.Angles) % GameConstants.Angles + 22) / 45 % 8 * 45;

    void Clear()
    {
        var playerstate = session.PlayerState;
        if (playerstate.VehicleGun is { } gun)
        {
            inventory.Take(gun, 1);
            if (weapons != null)
            {
                playerstate.Weapon = playerstate.ChosenWeapon =
                    playerstate.VehicleFrom is { } before && inventory.Has(before) && weapons.CanFire(before) ? before : weapons.BestWeapon(canFire: true);
                session.PlayerInput.SetHeld(ButtonType.Attack, true);
                weapons.DrawWeapon();
            }
        }
        (playerstate.Vehicle, playerstate.VehicleMap, playerstate.VehicleSpeed, playerstate.VehicleThrottle) = (null, null, 0, 0);
        (playerstate.VehicleGun, playerstate.VehicleFrom) = (null, null);
        crushed.Clear();
    }
}
