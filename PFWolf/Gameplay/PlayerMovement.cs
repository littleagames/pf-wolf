using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What the player's movement needs from the game</summary>
/// <param name="PlayerFactor">A factor from the player class (player.forwardmove, player.sidemove, player.crouchspeed), 1 when left out</param>
/// <param name="MaxPitch">How far up or down the view can look, in degrees</param>
/// <param name="PlayPlayerSound">A sound the acting player makes (bumping a wall)</param>
/// <param name="WallSpriteHit">The wall sprite panel the player's box at x, y (size either way) runs into among the tiles xl-xh, yl-yh, if any</param>
/// <param name="WallSpriteMoveFrom">Where a move starts, so a panel the player already overlaps there doesn't block it</param>
/// <param name="ActivateTrigger">Runs a mapdefs trigger (a walk-over one, stepped onto)</param>
/// <param name="Throttle">Riding a vehicle, a tic's forward/back control: how far it carries them, backwards below 0 (Gameplay/Vehicles.cs)</param>
/// <param name="Stalled">Riding, the vehicle couldn't move at all: it stops</param>
/// <param name="Walk">Riding one that walks, a tic's forward/back and sideways controls: how far it steps ahead and to the right; null for one with a throttle</param>
internal sealed record PlayerMovementHooks(
    Func<string, double> PlayerFactor,
    Func<double> MaxPitch,
    Action<string> PlayPlayerSound,
    Func<int, int, int, int, int, int, long, WallSpriteSpan?> WallSpriteHit,
    Action<int, int> WallSpriteMoveFrom,
    Action<MapTriggerTranslation, int, int, ControlDir> ActivateTrigger,
    Func<int, uint, int>? Throttle = null,
    Action? Stalled = null,
    Func<bool>? AreasFollowPlayer = null,
    Func<bool>? AreasMarkPlayer = null,
    Func<int, int, uint, (int Ahead, int Right)?>? Walk = null);

/// <summary>
/// The acting player's movement: turning, looking up and down, walking and strafing from their
/// input, and the move itself -- blocked by walls, MovingWalls, diagonals, wall sprites and
/// actors, sliding along what it can -- then the walk-over and floor triggers it steps onto.
/// </summary>
internal sealed class PlayerMovement(
    MapManager map,
    AudioManager audio,
    PushWalls pushWalls,
    GameSession session,
    PlayerMovementHooks hooks)
{
    // The diagonal shape the player last ran into in TryMove, for ClipMove to slide along
    WallShape diagonalblock;

    // The panel the player last ran into in TryMove, for ClipMove to slide along
    WallSpriteSpan? wallspriteblock;

    /// <summary>The cardinal direction the player faces, as PressUse reckons it</summary>
    internal static ControlDir FacingDir(int angle) =>
        angle < GameConstants.Angles / 8 || angle > 7 * GameConstants.Angles / 8 ? ControlDir.East
        : angle < 3 * GameConstants.Angles / 8 ? ControlDir.North
        : angle < 5 * GameConstants.Angles / 8 ? ControlDir.West
        : ControlDir.South;

    internal void ControlMovement(Entities.Actors.Actor ob)
    {
        const int ANGLES = GameConstants.Angles;
        var playerinput = session.PlayerInput;
        var playerstate = session.PlayerState;
        var tics = session.Tics;
        int angle;
        int angleunits;

        playerstate.ThrustSpeed = 0;

        // Manning a mounted gun, they turn but don't move (Gameplay/MountedWeapons.cs), nor
        // riding, where the vehicle carries them (Gameplay/Vehicles.cs); with something latched
        // on, they move that many times slower (Gameplay/Latching.cs); watching a cutscene
        // (A_Cinematic) they turn but don't move either
        bool riding = playerstate.Vehicle != null;
        bool mounted = playerstate.Mount != null || riding || playerstate.CinematicTics > 0;
        int slowdown = Math.Max(playerstate.MoveSlowdown, 1);
        void Move(int moveAngle, int speed)
        {
            if (!mounted)
                Thrust(moveAngle, speed / slowdown);
        }

        // The player class's speeds: player.forwardmove forwards and back, player.sidemove strafing
        double forward = hooks.PlayerFactor("player.forwardmove"), side = hooks.PlayerFactor("player.sidemove");
        if (playerstate.Crouching)          // and player.crouchspeed either way while they crouch (Gameplay/Crouching.cs)
        {
            double crouched = hooks.PlayerFactor("player.crouchspeed");
            (forward, side) = (forward * crouched, side * crouched);
        }

        //
        // looking up and down: only the view, which SetupPitch keeps within what it can show
        //
        if (playerinput.CenterView)
            playerstate.Pitch = 0;
        else if (playerinput.Pitch != 0)
            playerstate.Pitch = Math.Clamp(playerstate.Pitch + playerinput.Pitch, -hooks.MaxPitch(), hooks.MaxPitch());

        if (playerinput.IsPressed(ButtonType.StrafeLeft))
        {
            angle = ob.Angle + ANGLES / 4;
            if (angle >= ANGLES)
                angle -= ANGLES;
            if (playerinput.IsPressed(ButtonType.Run))
                Move(angle, (int)(GameConstants.RunMove * GameConstants.MoveScale * tics * side));
            else
                Move(angle, (int)(GameConstants.BaseMove * GameConstants.MoveScale * tics * side));
        }

        if (playerinput.IsPressed(ButtonType.StrafeRight))
        {
            angle = ob.Angle - ANGLES / 4;
            if (angle < 0)
                angle += ANGLES;
            if (playerinput.IsPressed(ButtonType.Run))
                Move(angle, (int)(GameConstants.RunMove * GameConstants.MoveScale * tics * side));
            else
                Move(angle, (int)(GameConstants.BaseMove * GameConstants.MoveScale * tics * side));
        }

        //
        // a controller stick's strafe, as far as it's pushed
        //
        if (playerinput.ControlStrafe != 0)
        {
            angle = ob.Angle + (playerinput.ControlStrafe > 0 ? -ANGLES / 4 : ANGLES / 4);
            if (angle < 0)
                angle += ANGLES;
            else if (angle >= ANGLES)
                angle -= ANGLES;
            Move(angle, (int)(Math.Abs(playerinput.ControlStrafe) * GameConstants.MoveScale * side));
        }

        StartQuickTurn(ob, playerinput, playerstate);

        //
        // side to side move (not in the middle of a quick turn, as bstone)
        //
        if (playerstate.TurnAround == 0 && playerinput.IsPressed(ButtonType.Strafe))
        {
            //
            // strafing
            //
            //
            if (playerinput.ControlX > 0)
            {
                angle = ob.Angle - ANGLES / 4;
                if (angle < 0)
                    angle += ANGLES;
                Move(angle, (int)(playerinput.ControlX * GameConstants.MoveScale * side));      // move to left
            }
            else if (playerinput.ControlX < 0)
            {
                angle = ob.Angle + ANGLES / 4;
                if (angle >= ANGLES)
                    angle -= ANGLES;
                Move(angle, (int)(-playerinput.ControlX * GameConstants.MoveScale * side));     // move to right
            }
        }
        else
        {
            //
            // not strafing
            //
            // a zoomed scope turns slower (Gameplay/WeaponZoom.cs)
            int angleScale = GameConstants.AngleScale * Math.Max(playerstate.TurnSlowdown, 1);

            // a quick turn turns as fast as the keys can, whatever else is pressed (bstone ControlMovement)
            int controlx = playerstate.TurnAround == 0 ? playerinput.ControlX
                : Math.Sign(playerstate.TurnAround) * 100 * (int)tics;

            playerstate.AngleFrac += (short)controlx;
            angleunits = playerstate.AngleFrac / angleScale;
            playerstate.AngleFrac -= (short)(angleunits * angleScale);
            ob.Angle -= (short)angleunits;

            if (ob.Angle >= ANGLES)
                ob.Angle -= ANGLES;
            if (ob.Angle < 0)
                ob.Angle += ANGLES;

            // once it's gone far enough it ends exactly on the angle it was for
            if (playerstate.TurnAround != 0)
            {
                int left = playerstate.TurnAround - angleunits;
                if (Math.Sign(left) != Math.Sign(playerstate.TurnAround))
                {
                    playerstate.TurnAround = 0;
                    ob.Angle = (short)playerstate.TurnAngle;
                }
                else
                    playerstate.TurnAround = left;
            }
        }

        //
        // riding: forward and back are the throttle, and the vehicle carries them the way they
        // face (or back, in reverse); one that can't move at all has run into something and stops
        //
        if (riding)
        {
            // one that walks (a mech) steps as they would on foot, sideways too; not during a cutscene
            bool still = playerstate.CinematicTics > 0;
            if (hooks.Walk?.Invoke(still ? 0 : playerinput.ControlY, still ? 0 : SideControl(playerinput, playerstate, tics), tics) is { } step)
            {
                if (step.Right != 0)
                    Thrust((ob.Angle + (step.Right > 0 ? 3 : 1) * (ANGLES / 4)) % ANGLES, Math.Abs(step.Right));
                if (step.Ahead != 0)
                    Thrust(step.Ahead > 0 ? ob.Angle : (ob.Angle + ANGLES / 2) % ANGLES, Math.Abs(step.Ahead));
                return;
            }

            if (hooks.Throttle?.Invoke(playerinput.ControlY, tics) is { } carry and not 0)
            {
                var (fromx, fromy) = (ob.X, ob.Y);
                Thrust(carry > 0 ? ob.Angle : (ob.Angle + ANGLES / 2) % ANGLES, Math.Abs(carry));
                if (ob.X == fromx && ob.Y == fromy)
                    hooks.Stalled?.Invoke();
            }
            return;
        }

        //
        // forward/backwards move
        //
        if (playerinput.ControlY < 0)
        {
            Move(ob.Angle, (int)(-playerinput.ControlY * GameConstants.MoveScale * forward)); // move forwards
        }
        else if (playerinput.ControlY > 0)
        {
            angle = ob.Angle + ANGLES / 2;
            if (angle >= ANGLES)
                angle -= ANGLES;
            Move(angle, (int)(playerinput.ControlY * GameConstants.BackMoveScale * forward));          // move backwards
        }
    }

    // How far the controls ask to go sideways this frame, right above 0: the strafe keys, a
    // stick's strafe, and turning with the strafe button held, as ControlMovement strafes on foot
    static int SideControl(Entities.PlayerInput input, Entities.PlayerState state, uint tics)
    {
        int key = (input.IsPressed(ButtonType.Run) ? GameConstants.RunMove : GameConstants.BaseMove) * (int)tics;
        int side = input.ControlStrafe;
        if (input.IsPressed(ButtonType.StrafeLeft))
            side -= key;
        if (input.IsPressed(ButtonType.StrafeRight))
            side += key;
        if (state.TurnAround == 0 && input.IsPressed(ButtonType.Strafe))
            side += input.ControlX;
        return side;
    }

    /// <summary>
    /// Starts a quick turn when its button is down and none is under way (bstone CheckKeys):
    /// a quarter turn left or right, or a half turn (rightwards). Held down, it turns again once
    /// the last is done.
    /// </summary>
    internal static void StartQuickTurn(Entities.Actors.Actor ob, Entities.PlayerInput input, Entities.PlayerState state)
    {
        const int ANGLES = GameConstants.Angles;
        if (state.TurnAround != 0)
            return;

        // bstone checks them in this order, a later one taking over
        int degrees = 0;
        if (input.IsPressed(ButtonType.QuickLeft))
            degrees = -90;
        if (input.IsPressed(ButtonType.TurnAround))
            degrees = 180;
        if (input.IsPressed(ButtonType.QuickRight))
            degrees = 90;
        if (degrees == 0)
            return;

        // turning right takes the angle down, left up (the angle goes anticlockwise)
        state.TurnAround = degrees;
        state.TurnAngle = ((ob.Angle - degrees) % ANGLES + ANGLES) % ANGLES;
    }

    internal void Thrust(int angle, int speed)
    {
        var player = session.Player;
        int xmove, ymove;
        //
        // ZERO FUNNY COUNTER IF MOVED!
        //
        if (speed != 0)
            session.PlayerState.WaitingTics = 0;

        session.PlayerState.ThrustSpeed += speed;
        //
        // moving bounds speed
        //
        if (speed >= GameConstants.MinDist * 2)
            speed = (int)(GameConstants.MinDist * 2 - 1);

        // demos move the player exactly as v1.4 did, or they drift from what was recorded
        if ((session.DemoRecord || session.DemoPlayback))
        {
            xmove = MathUtils.FixedByFracOrig(speed, TrigTables.CosTable[angle]);
            ymove = -MathUtils.FixedByFracOrig(speed, TrigTables.SinTable[angle]);
        }
        else
        {
            xmove = MathUtils.FixedMul(speed, TrigTables.CosTable[angle]);
            ymove = -MathUtils.FixedMul(speed, TrigTables.SinTable[angle]);
        }

        ClipMove(player, xmove, ymove);
        Settle();
    }

    // The most a step of the acting player's can be (Thrust's bound), so it can't go through a wall
    private const int MaxStep = (int)(GameConstants.MinDist * 2 - 1);

    /// <summary>
    /// A script's move of the acting player (actor:move): so far (global units) as walking would
    /// take them -- stopped and slid along by what walking is, without the bump sound -- in steps
    /// no longer than Thrust's, each settling their tile, area and what they step onto as a step
    /// does. How far they went.
    /// </summary>
    internal (int X, int Y) MoveBy(int xmove, int ymove)
    {
        var player = session.Player;
        var (fromx, fromy) = (player.X, player.Y);
        long longest = Math.Max(Math.Abs((long)xmove), Math.Abs((long)ymove));
        int steps = (int)Math.Max((longest + MaxStep - 1) / MaxStep, 1);
        int donex = 0, doney = 0;
        for (int i = 1; i <= steps; i++)
        {
            int tox = (int)((long)xmove * i / steps), toy = (int)((long)ymove * i / steps);
            ClipMove(player, tox - donex, toy - doney, quiet: true);
            (donex, doney) = (tox, toy);
            Settle();
        }

        session.PlayerState.PlUX = (ushort)(player.X >> GameConstants.UnsignedShift);
        session.PlayerState.PlUY = (ushort)(player.Y >> GameConstants.UnsignedShift);
        return (player.X - fromx, player.Y - fromy);
    }

    /// <summary>
    /// After a move: the acting player's tile and area are where they are now, and the walk-over
    /// trigger, floors trigger or colors code of a tile they've stepped onto does its thing
    /// </summary>
    private void Settle()
    {
        var player = session.Player;
        var (oldtilex, oldtiley) = (player.TileX, player.TileY);
        player.TileX = (byte)(player.X >> (int)MapConstants.TileShift);                // scale to tile values
        player.TileY = (byte)(player.Y >> (int)MapConstants.TileShift);

        // A diagonal wall tile's open half has no area number (plane 0 holds the wall), so keep
        // the one the player walked in from.
        var areatile = map.FloorCode(player.TileX, player.TileY);
        if (map.ValidArea(areatile))
        {
            player.AreaNumber = map.AreaOfCode(player.TileX, player.TileY, areatile);

            // Into an area no open door joins to theirs (another floor code with no door
            // between, or a teleport's far end): with game-info rules.areas-follow-player, the areas
            // are joined up again from it, as Midnight Assault's Thrust did, so enemies there see
            // and hear them. With rules.areas-mark-player it's just added, keeping the ones they came
            // from, as Blake Stone's Thrust did. Wolf3D left it to the doors.
            var byplayer = session.Areas.AreaByPlayer;
            if (player.AreaNumber < byplayer.Length && byplayer[player.AreaNumber] == 0)
            {
                if (hooks.AreasFollowPlayer?.Invoke() == true)
                    session.Areas.ConnectAreas(map.Players.Select(pawn => (int)pawn.AreaNumber), map.Floors.NumAreas);
                else if (hooks.AreasMarkPlayer?.Invoke() == true)
                    session.Areas.MarkArea(player.AreaNumber);
            }
        }

        //
        // mapdefs walk-over trigger (the end-of-castle exit) on the tile just stepped onto
        //
        if ((player.TileX != oldtilex || player.TileY != oldtiley)
            && map.GetTrigger(player.TileX, player.TileY) is { IsWalkOver: true } trigger)
            hooks.ActivateTrigger(trigger, player.TileX, player.TileY, FacingDir(player.Angle));

        // mapdefs floors trigger: a floor code that does something when stepped onto (Blake Stone's way out)
        if ((player.TileX != oldtilex || player.TileY != oldtiley)
            && map.Floors.Triggers.TryGetValue(areatile, out var floorAction))
        {
            Entities.MapTriggerRegistry.Invoke(floorAction, new Entities.TriggerActivation(player.TileX, player.TileY,
                FacingDir(player.Angle), player, map.GetTag(player.TileX, player.TileY)));
        }
        // else a map-info colors code there (Blake Stone's): the level's colors change to it
        else if (player.TileX != oldtilex || player.TileY != oldtiley)
            map.StepOntoColorsCode(player.TileX, player.TileY);
    }

    // The move ClipMove is trying: from where, and how far (TryMove's shove of an actor in the way)
    private int moveFromX, moveFromY, moveX, moveY;

    internal bool TryMove(Entities.Actors.Actor ob)
    {
        const long PLAYERSIZE = GameConstants.PlayerSize;
        uint xl, yl, xh, yh, x, y;
        Actor? check;

        xl = (uint)((ob.X - PLAYERSIZE) >> (int)MapConstants.TileShift);
        yl = (uint)((ob.Y - PLAYERSIZE) >> (int)MapConstants.TileShift);

        xh = (uint)((ob.X + PLAYERSIZE) >> (int)MapConstants.TileShift);
        yh = (uint)((ob.Y + PLAYERSIZE) >> (int)MapConstants.TileShift);

        const long PUSHWALLMINDIST = PLAYERSIZE;
        bool nearwallsprite = false;

        //
        // check for solid walls
        //
        bool riding = session.PlayerState.Vehicle != null;
        for (y = yl; y <= yh; y++)
        {
            for (x = xl; x <= xh; x++)
            {
                // a vehicle can't go onto a dock (Gameplay/Vehicles.cs), and a player on foot
                // not onto a players' blocktile (water only a vehicle crosses)
                if (riding ? map.IsDock((int)x, (int)y) : map.BlocksPlayer((int)x, (int)y))
                    return false;

                check = map.ActorAt[x, y];

                // a BLOCKSTILE actor blocks only its own tile, as a static thing does (bstone's
                // FL_FAKE_STATIC: alien canisters, gurneys, crates), not up to a tile from its center
                if (check is ActorMark { Who: var still } && still.HasFlag("BLOCKSTILE") && MapManager.IsSolidActor(still))
                    return false;

                if (check != null && check is not ActorMark)       // enemies are checked below
                {
                    if (check is WallSpriteBlocker)
                        nearwallsprite = true;          // only its panel blocks: checked below
                    else if (map.TileMap[x, y] == GameConstants.BitWall
                        && pushWalls.MovingWalls.Find(p => p.X == x && p.Y == y) is { } pw)    // back of a moving pushwall?
                    {
                        switch (pw.Dir)
                        {
                            case ControlDir.North:
                                if (ob.Y - PUSHWALLMINDIST <= (pw.Y << (int)MapConstants.TileShift) + ((63 - pw.Pos) << 10))
                                    return false;
                                break;
                            case ControlDir.West:
                                if (ob.X - PUSHWALLMINDIST <= (pw.X << (int)MapConstants.TileShift) + ((63 - pw.Pos) << 10))
                                    return false;
                                break;
                            case ControlDir.East:
                                if (ob.X + PUSHWALLMINDIST >= (pw.X << (int)MapConstants.TileShift) + (pw.Pos << 10))
                                    return false;
                                break;
                            case ControlDir.South:
                                if (ob.Y + PUSHWALLMINDIST >= (pw.Y << (int)MapConstants.TileShift) + (pw.Pos << 10))
                                    return false;
                                break;
                        }
                    }
                    else if (map.WallShapes[x, y] is var shape and not WallShape.Square)
                    {
                        //
                        // a diagonal only blocks on its solid side of the face
                        //
                        if (Diagonals.BoxHitsDiagonal(shape, (int)x, (int)y, ob.X, ob.Y, PLAYERSIZE))
                        {
                            diagonalblock = shape;
                            return false;
                        }
                    }
                    else return false;
                }
            }
        }

        //
        // a wall sprite only blocks along its panel (Rendering/WallSprites.cs)
        //
        if (nearwallsprite
            && hooks.WallSpriteHit((int)xl, (int)yl, (int)xh, (int)yh, ob.X, ob.Y, PLAYERSIZE) is { } panel)
        {
            wallspriteblock = panel;
            return false;
        }

        //
        // check for actors: a living actor marked on a tile near the player
        // (MapManager.MarkActorTile), and within MinActorDist of it (or game-info rules.enemy-space),
        // blocks the move -- or, if its class gives a radius, within that and the player's own size
        //
        if (yl > 0)
            yl--;
        if (yh < map.MapHeight - 1)
            yh++;
        if (xl > 0)
            xl--;
        if (xh < map.MapWidth - 1)
            xh++;

        for (y = yl; y <= yh; y++)
        {
            for (x = xl; x <= xh; x++)
            {
                if (map.ActorMarkAt((int)x, (int)y) is not { } actor || !MapManager.IsSolidActor(actor)
                    || actor.HasFlag("BLOCKSTILE"))      // checked with the walls above
                    continue;

                long reach = actor.Reach(PLAYERSIZE, session.EnemySpace * GameConstants.MinActorDist / GameConstants.TextureSize);
                var deltax = ob.X - actor.X;
                if (deltax < -reach || deltax > reach)
                    continue;
                var deltay = ob.Y - actor.Y;
                if (deltay < -reach || deltay > reach)
                    continue;

                // One not against the player gets out of their way, when they walk into it (not
                // only stand beside it, or back off from it)
                if (ob is Entities.Actors.PlayerPawn pawn
                    && (long)moveX * (actor.X - moveFromX) + (long)moveY * (actor.Y - moveFromY) > 0)
                    actor.ShovedBy(pawn);
                return false;
            }
        }

        return true;
    }

    /// <param name="quiet">Not the bump sound when it's stopped (a script's move)</param>
    internal void ClipMove(Entities.Actors.Actor ob, int xmove, int ymove, bool quiet = false)
    {
        int basex, basey;

        basex = ob.X;
        basey = ob.Y;
        (moveFromX, moveFromY, moveX, moveY) = (basex, basey, xmove, ymove);

        ob.X = basex + xmove;
        ob.Y = basey + ymove;
        diagonalblock = WallShape.Square;
        wallspriteblock = null;
        hooks.WallSpriteMoveFrom(basex, basey);
        if (TryMove(ob))
            return;

        if ((session.NoClip != 0) && ob.X > 2 * MapConstants.TileGlobal && ob.Y > 2 * MapConstants.TileGlobal
            && ob.X < (((int)(map.MapWidth - 1)) << (int)MapConstants.TileShift)
            && ob.Y < (((int)(map.MapHeight - 1)) << (int)MapConstants.TileShift))
            return;         // walk through walls

        if (!quiet && !audio.IsAnySoundPlaying())
             hooks.PlayPlayerSound("world/hitwall");

        //
        // ran into a diagonal face: slide along it (the move's part in the face's direction),
        // since neither axis on its own gets past a 45 degree wall
        //
        if (diagonalblock != WallShape.Square)
        {
            bool nwToSe = diagonalblock is WallShape.SolidNE or WallShape.SolidSW;
            int along = nwToSe ? (xmove + ymove) / 2 : (xmove - ymove) / 2;
            ob.X = basex + along;
            ob.Y = basey + (nwToSe ? along : -along);
            if (TryMove(ob))
                return;
        }

        //
        // ran into a wall sprite's panel: slide along it, which for a diagonal one neither
        // axis on its own would
        //
        if (wallspriteblock is { } panel)
        {
            double ux = (panel.X2 - panel.X1) / panel.Length, uy = (panel.Y2 - panel.Y1) / panel.Length;
            double along = xmove * ux + ymove * uy;
            ob.X = basex + (int)(along * ux);
            ob.Y = basey + (int)(along * uy);
            if (TryMove(ob))
                return;
        }

        ob.X = basex + xmove;
        ob.Y = basey;
        if (TryMove(ob))
            return;

        ob.X = basex;
        ob.Y = basey + ymove;
        if (TryMove(ob))
            return;

        ob.X = basex;
        ob.Y = basey;
    }
}
