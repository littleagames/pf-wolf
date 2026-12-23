using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Entities.Actors;

namespace PFWolf.Rendering;

/// <summary>What drawing the sprites needs from the game</summary>
/// <param name="WeaponShapeName">The weapon in hand's sprite this frame (WeaponInHand), or null</param>
/// <param name="IsPlayerBody">Whether an actor is one of the players' bodies (they turn by their Angle)</param>
/// <param name="VisiblePlayerBody">A player's body to draw this frame, if any (not the one the camera looks through)</param>
/// <param name="DrawnSprite">The sprite to draw for an actor's frame (a body shows its weapon's bodysprite)</param>
/// <param name="SpriteExists">Whether there's a sprite picture of that name</param>
/// <param name="DeathCamSprite">The death cam's banner, while it shows (Gameplay/PlayerDeath.cs)</param>
/// <param name="WeaponScale">How big the weapon in hand is drawn (game-info weapon-scale)</param>
/// <param name="DrawCrosshair">The crosshair over the weapon, when the crosshair setting is on (Rendering/Crosshair.cs)</param>
internal sealed record SpriteDrawingHooks(
    Func<string?> WeaponShapeName,
    Func<Entities.Actors.Actor, bool> IsPlayerBody,
    Func<PlayerPawn, Entities.Actors.Actor?> VisiblePlayerBody,
    Func<Entities.Actors.Actor, string> DrawnSprite,
    Func<string, bool> SpriteExists,
    Func<Entities.Actors.Actor?> DeathCamSprite,
    Func<double> WeaponScale,
    Action? DrawCrosshair = null);
/// <summary>
/// The level's sprites: each actor and item worth drawing is placed on the view (TransformActor),
/// given the sprite for its angle to the viewer (CalcRotate), and they're drawn farthest first
/// behind the walls in front of them (DrawScaleds), wall sprites, weather and particles among
/// them; then the weapon in hand over everything (DrawPlayerWeapon).
/// </summary>
internal sealed class SpriteDrawing(
    AssetManager assets,
    MapManager map,
    TranslationManager translations,
    Lighting lighting,
    SpriteScaler scaler,
    WallSpriteDrawing wallSprites,
    Weather weather,
    Particles particles,
    PointDrawing points,
    RenderState render,
    WeaponBob weaponBob,
    GameSession session,
    SpriteDrawingHooks hooks)
{
    internal VisibleObject[] VisList = new VisibleObject[GameConstants.MaxVisible];

    /// <summary>Where moving things are drawn between tics (Rendering/FrameInterpolation.cs); unset, where they are</summary>
    internal FrameInterpolation? Interpolation { get; set; }

    /// <summary>
    /// Whether an actor is drawn where it really is (TransformActor), as vanilla drew everything
    /// in its objlist, rather than in the middle of its tile as a static: anything with a Chase
    /// or awake, and any Monster, even one with no Chase (the Pac-Man ghosts walk in their Spawn
    /// state, and drawn as statics they'd jump a tile ahead of themselves). Blake Stone's machines
    /// (steam vents, lights, barriers) are too: they're in its objlist, so they count as seen
    /// from a neighbouring tile and wake once seen, as the DOS game's did (demos rely on it).
    /// Panels (wall sprites) keep their own drawing.
    /// </summary>
    internal static bool DrawnAsActor(Entities.Actors.Actor actor) =>
        actor.ResolvedStates.ContainsKey("Chase") || actor.Active == ActiveType.Yes
        || actor is Monster && !WallSprites.IsWallSprite(actor);

    /// <summary>The sprite drawn over the view while a demo plays or records (id's "DEMO")</summary>
    private const string DemoSprite = "DEMOA0";

    /*
========================
=
= TransformTile
=
= Takes paramaters:
=   tx,ty               : tile the object is centered in
=
= globals:
=   ViewX,ViewY         : point of view
=   ViewCos,ViewSin     : sin/cos of ViewAngle
=   scale               : conversion from global value to screen value
=
= sets:
=   screenx,transx,transy,screenheight: projected edge location and size
=
= Returns true if the tile is withing getting distance
=
========================
*/

    internal bool TransformTile(int tx, int ty, ref short dispx, ref short dispheight)
    {
        int gx, gy, gxt, gyt, nx, ny;

        //
        // translate point to view centered coordinates
        //
        gx = ((int)tx << MapConstants.TileShift) + 0x8000 - render.ViewX;
        gy = ((int)ty << MapConstants.TileShift) + 0x8000 - render.ViewY;

        //
        // calculate newx
        //
        gxt = MathUtils.FixedMul(gx, render.ViewCos);
        gyt = MathUtils.FixedMul(gy, render.ViewSin);
        nx = gxt - gyt - 0x2000;            // 0x2000 is size of object

        //
        // calculate newy
        //
        gxt = MathUtils.FixedMul(gx, render.ViewSin);
        gyt = MathUtils.FixedMul(gy, render.ViewCos);
        ny = gyt + gxt;


        //
        // calculate height / perspective ratio
        //
        if (nx < GameConstants.MinDist)                 // too close, don't overflow the divide
            dispheight = 0;
        else
        {
            dispx = (short)(render.CenterX + ny * render.Scale / nx);
            dispheight = (short)(render.HeightNumerator / (nx >> 8));
        }

        //
        // see if it should be grabbed
        //
        if (nx < MapConstants.TileGlobal && ny > -MapConstants.TileGlobal / 2 && ny < MapConstants.TileGlobal / 2)
            return true;
        else
            return false;
    }

    // Computes an actor's screen-space hit-testing/scale data (ViewX/TransX/ViewHeight) from
    // the fixed-point X/Y that Monster's movement code maintains, so enemies,
    // projectiles and the BJ-victory actor can be both rendered and (enemies) shot at.
    // Between tics, from where it's drawn this frame (Rendering/FrameInterpolation.cs).
    internal void TransformActor(Entities.Actors.Actor ob)
    {
        var (x, y) = Interpolation?.PositionOf(ob) ?? (ob.X, ob.Y);
        TransformActorAt(ob, x, y, render.ViewX, render.ViewY, render.ViewSin, render.ViewCos);
    }

    /// <summary>TransformActor from a view other than this frame's (the player's, see PlayerSight)</summary>
    internal void TransformActorFrom(Entities.Actors.Actor ob, int fromx, int fromy, int fromsin, int fromcos) =>
        TransformActorAt(ob, ob.X, ob.Y, fromx, fromy, fromsin, fromcos);

    void TransformActorAt(Entities.Actors.Actor ob, int atx, int aty, int fromx, int fromy, int fromsin, int fromcos)
    {
        var gx = atx - fromx;
        var gy = aty - fromy;

        var gxt = MathUtils.FixedMul(gx, fromcos);
        var gyt = MathUtils.FixedMul(gy, fromsin);
        var nx = gxt - gyt - GameConstants.ActorSize;

        gxt = MathUtils.FixedMul(gx, fromsin);
        gyt = MathUtils.FixedMul(gy, fromcos);
        var ny = gyt + gxt;

        ob.TransX = nx;

        if (nx < GameConstants.MinDist)
        {
            ob.ViewHeight = 0;
            return;
        }

        ob.ViewX = (short)(render.CenterX + ny * render.Scale / nx);
        ob.ViewHeight = (ushort)(render.HeightNumerator / (nx >> 8));
    }

    internal readonly Dictionary<(string, string), bool> DirectionalSpriteCache = [];

    // There's no per-frame "rotate" flag in the actordefs schema -- the engine infers it
    // from how many sprite variants actually exist. Walk-cycle sprites (e.g. GARDB1..B8)
    // have 8-directional rotation frames; bosses like Hans only have a single front-facing
    // frame per letter (HANSA0, HANSB0, ...) with no rotations, so they default to 0.
    // Any of the 8 views counts: a mod can add views 2-8 to a frame and leave the front to
    // the game's own single view (multiplayer.pk3's shooting guards, GARDF2..F8 beside GARDF0).
    internal bool HasDirectionalSprites(string sprite, string frameLetter)
    {
        if (DirectionalSpriteCache.TryGetValue((sprite, frameLetter), out var cached))
            return cached;

        var names = Entities.Actors.ActorStateFrame.ShapeNames(sprite, frameLetter);
        bool hasRotations = false;
        for (int r = 1; r <= 8 && !hasRotations; r++)       // no lambda: its closure would be made on every call
            hasRotations = hooks.SpriteExists(names[r]);
        DirectionalSpriteCache[(sprite, frameLetter)] = hasRotations;
        return hasRotations;
    }

    /// <summary>
    /// The picture of an actor's frame from where it's seen (after TransformActor): the view
    /// for its rotation when the frame has views, else its single view (letter 0). A view the
    /// frame lacks falls back to the single view, when there is one.
    /// </summary>
    internal string ActorShapeName(string sprite, string frameLetter, Entities.Actors.Actor actor)
    {
        var names = Entities.Actors.ActorStateFrame.ShapeNames(sprite, frameLetter);
        var single = names[0];
        if (!HasDirectionalSprites(sprite, frameLetter))
            return single;

        var view = names[CalcRotate(actor)];
        return hooks.SpriteExists(view) || !hooks.SpriteExists(single) ? view : single;
    }

    /// <summary>The picture of a frame seen from the front: view 1, else its single view</summary>
    internal string FrontShapeName(string sprite, string frameLetter)
    {
        var names = Entities.Actors.ActorStateFrame.ShapeNames(sprite, frameLetter);
        return hooks.SpriteExists(names[1]) ? names[1] : names[0];
    }

    internal int CalcRotate(Entities.Actors.Actor ob)
    {
        var viewangle = (int)(render.ViewAngle + (render.CenterX - ob.ViewX) / (8 * render.ProjectionWidth / 320.0));

        // A projectile (Rocket, the Death Knight's HeavyRocket) has no Dir -- it flies at an
        // arbitrary angle -- so it rotates by its heading. So does the player's body.
        int angle;
        if (ob.HasFlag("PROJECTILE") || hooks.IsPlayerBody(ob))
            angle = (viewangle - 180) - ob.Angle;
        else if (AimAngle(ob) is { } facing)
            angle = (viewangle - 180) - facing;
        else if (ob.Dir == ObjDir.NoDir)
            return 1;                                   // facing no way: toward whoever looks
        else
            angle = (viewangle - 180) - GameConstants.DirAngle[(byte)ob.Dir];

        angle += GameConstants.Angles / 16;
        while (angle >= GameConstants.Angles) angle -= GameConstants.Angles;
        while (angle < 0) angle += GameConstants.Angles;

        return (angle / (GameConstants.Angles / 8)) + 1;
    }

    /// <summary>
    /// The way an enemy is drawn facing, when not the way it's going: at the player it's after
    /// while it attacks. The original only drew attacks from the front (it always faced you);
    /// with views for them (multiplayer.pk3) the others see it aim at whoever it shoots. Only
    /// for show: reads the target without picking one (Monster.Target would).
    /// </summary>
    internal int? AimAngle(Entities.Actors.Actor ob)
    {
        if (ob is not Entities.Actors.Monster { TargetIfAny: { } target }
            || ob.CurrentState?.StateName?.Equals("Attack", StringComparison.OrdinalIgnoreCase) != true)
            return null;

        var fangle = Math.Atan2(ob.Y - target.Y, target.X - ob.X);
        if (fangle < 0)
            fangle += GameConstants.MathPi * 2;
        return (int)(fangle / (GameConstants.MathPi * 2) * GameConstants.Angles) % GameConstants.Angles;
    }

    internal void DrawScaleds()
    {
        int visptr = 0;

        //
        // place static objects
        //
        //for (statptr = 0; statptr != laststatobj; statptr++)
        var actorList = map.GetActors();
        var looker = session.Camera.Target;

        var node = actorList.First;
        while (node != null)
        {
            var actor = node.Value;
            node = node.Next;

            if (actor == null)
                continue;                                               // object has been deleted

            // Its colors (the pawn's, for a player's body)
            var translation = translations.TableOf(actor);

            if (actor is PlayerPawn pawn)
            {
                if (hooks.VisiblePlayerBody(pawn) is not { } body)
                    continue;                                           // looked through, or with no sprites
                actor = body;                                           // what others see of them (Gameplay/PlayerBodies.cs)
            }
            else if (actor == looker)
                continue;                                               // the one looked through

            // The slot's entry from an earlier frame, filled in afresh: not one made for each
            // thing each frame. It's only kept (visptr moves on) if the thing's drawn. Every
            // thing in view gets one (the list grows); only the nearest MaxVisible are drawn.
            if (visptr == VisList.Length)
                Array.Resize(ref VisList, VisList.Length * 2);
            VisibleObject visptr_val = VisList[visptr] ??= new VisibleObject();
            visptr_val.Reset();
            visptr_val.Translation = translation;
            if (actor.CurrentState == null)
                continue;
            visptr_val.Bright = lighting.Shading && Lighting.IsBright(actor);
            visptr_val.Lighten = lighting.Shading ? Lighting.Lighten(actor) : 0;

            // A marker with no sprite (a patrol point) takes no VisList slot. Inventory still
            // goes through below, where touching it is what picks it up.
            if (actor.CurrentState.Sprite == "TNT1" && actor is not Inventory)
                continue;

            // Enemies (Entities.Actors.Monster) move between tiles and need 8-way rotation, so
            // they're transformed like legacy "active objects" (TransformActor/CalcRotate,
            // fixed-point X/Y, checked against all 9 surrounding spotvis tiles) instead of
            // the tile-snapped, always-front-facing path decorations/pickups use below.
            // Projectiles and their smoke/explosions (spawned Active by SpawnAtActor) fly
            // between tiles too, so they take the same path.
            if (DrawnAsActor(actor))
            {
                var atx = actor.TileX;
                var aty = actor.TileY;
                if (!OnMap(actor, atx, aty))
                    continue;

                // A neighbouring tile only counts while it's open floor: a wall the player
                // sees isn't somewhere the actor could be showing from. One on the map's edge
                // has neighbours off it, which count as unseen.
                bool Seen(int x, int y) => map.InMap(x, y) && map.Spotvis[x, y] && map.TileMap[x, y] == 0;
                // One on another story is seen over the walls round it too (a sniper behind a
                // window that's a wall on the player's story, where the view's rays stop): open
                // floor the player sees within two tiles counts. It's clipped against what's in
                // front of it in each column as it's drawn.
                bool SeenNear()
                {
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (Seen(atx + dx, aty + dy))
                                return true;
                    return false;
                }
                if (!(map.Spotvis[atx, aty]
                    || Seen(atx - 1, aty)
                    || Seen(atx + 1, aty)
                    || Seen(atx, aty - 1)
                    || Seen(atx - 1, aty - 1)
                    || Seen(atx + 1, aty - 1)
                    || Seen(atx, aty + 1)
                    || Seen(atx - 1, aty + 1)
                    || Seen(atx + 1, aty + 1)
                    || !map.OnPlayersStory(actor) && SeenNear()))
                {
                    actor.RuntimeFlags &= ~ObjFlags.Visible;
                    continue;
                }

                // Once near enough to the view, an enemy is awake for good (MapManager.DoActor);
                // with others, what they see wakes it instead (WakeSeenEnemies)
                if (actor is Entities.Actors.Monster && session.GameMode == GameMode.Single)
                    actor.Active = ActiveType.Yes;

                // Too close or far away to draw: as the original, it keeps whether it was
                // on screen last frame (enemy aim reads that)
                TransformActor(actor);
                if (actor.ViewHeight == 0)
                    continue;

                actor.RuntimeFlags |= ObjFlags.Visible;

                var sprite = hooks.DrawnSprite(actor);                        // a player's body shows their weapon
                visptr_val.ShapeNum = ActorShapeName(sprite, actor.CurrentState.FrameLetter, actor);
                visptr_val.ViewX = actor.ViewX;
                visptr_val.ViewHeight = (short)actor.ViewHeight;
                PlaceOnStory(visptr_val, actor);

                // A cloaked enemy shows for a frame when it's hit (bstone's FL2_DAMAGE_CLOAK)
                visptr_val.Cloaked = actor.Cloaked && !actor.CloakHit && actor.Hitpoints > 0;
                actor.CloakHit = false;

                visptr_val.TileX = atx;
                visptr_val.TileY = aty;
                visptr_val.WorldX = actor.X;
                visptr_val.WorldY = actor.Y;
                visptr++;
                continue;
            }

            visptr_val.ShapeNum = actor.CurrentState.GetShapeName(ObjDir.NoDir);

            // A panel (GameHost.cs) is drawn column by column, clipped per column,
            // so it's placed by its own geometry rather than as a billboard in its tile.
            if (WallSprites.IsWallSprite(actor))
            {
                if (wallSprites.WallSpriteSeen(actor) && wallSprites.TransformWallSprite(actor, visptr_val))
                {
                    PlaceOnStory(visptr_val, actor);
                    visptr_val.TileX = actor.TileX;
                    visptr_val.TileY = actor.TileY;
                    (visptr_val.WorldX, visptr_val.WorldY) = Lighting.TileCenter(actor.TileX, actor.TileY);
                    visptr++;
                }
                continue;
            }

            // Whether it's on screen counts for things that stand still too (a Blake Stone steam
            // vent only lets off steam while it's seen, bstone's FL_VISIBLE)
            if (!OnMap(actor, (int)actor.Position.X, (int)actor.Position.Y))
                continue;
            if (!map.Spotvis[(int)actor.Position.X, (int)actor.Position.Y])
            {
                actor.RuntimeFlags &= ~ObjFlags.Visible;
                continue;                                               // not visable
            }

            // Picking it up is TouchItems' job (Rendering/PlayerView.cs), not the renderer's
            TransformTile((int)actor.Position.X, (int)actor.Position.Y, ref visptr_val.ViewX, ref visptr_val.ViewHeight);

            if (visptr_val.ViewHeight == 0)
                continue;                                               // to close to the object
            actor.RuntimeFlags |= ObjFlags.Visible;
            PlaceOnStory(visptr_val, actor);

            // One drawn from its sides (a parked vehicle, VAJPA1-A8) shows the side it's seen
            // from, by the way it faces; the rest always face whoever looks
            var frame = actor.CurrentState;
            if (actor.Dir != ObjDir.NoDir && HasDirectionalSprites(frame.Sprite, frame.FrameLetter))
            {
                actor.ViewX = visptr_val.ViewX;
                visptr_val.ShapeNum = ActorShapeName(frame.Sprite, frame.FrameLetter, actor);
            }

            visptr_val.TileX = (byte)actor.Position.X;
            visptr_val.TileY = (byte)actor.Position.Y;
            (visptr_val.WorldX, visptr_val.WorldY) = Lighting.TileCenter(visptr_val.TileX, visptr_val.TileY);
            visptr++;
        }

        // Rain, snow and particles go in among the sprites by distance (PointDrawing.cs)
        points.Clear();
        weather.ProjectWeather();
        particles.Project();
        points.Sort();

        //
        // draw from back to front: smallest on screen (farthest) first, and at the same size in
        // the order they were placed, as the original's selection sort drew them. One as near as
        // 32000 high or more was never picked by it, so it's left out here too. With more in view
        // than MaxVisible, only the nearest are drawn.
        //
        if (SortKeys.Length < VisList.Length)
            SortKeys = new long[VisList.Length];
        int count = 0;
        for (int i = 0; i < visptr; i++)
        {
            var vis = VisList[i];
            if (vis.ViewHeight >= 32000)
                continue;
            // keep the slots' objects together: a left-out one swaps to the back, to be used again
            (VisList[count], VisList[i]) = (vis, VisList[count]);
            SortKeys[count] = ((long)vis.ViewHeight << 32) | (uint)i;
            count++;
        }
        Array.Sort(SortKeys, VisList, 0, count);

        for (int i = Math.Max(0, count - GameConstants.MaxVisible); i < count; i++)
        {
            var vis = VisList[i];
            points.DrawBeyond(vis.ViewHeight);
            if (vis.WallSprite != null)
                wallSprites.ScaleWallSprite(vis);
            else
                scaler.ScaleShape(vis);
        }

        points.DrawBeyond(int.MaxValue);    // and what's nearer than every sprite
    }

    // DrawScaleds' sort keys: a slot's height on screen, then its place in the list
    long[] SortKeys = [];

    // The things already reported off the map (OnMap), each once
    readonly HashSet<Entities.Actors.Actor> reportedOffMap = [];

    /// <summary>
    /// Whether a thing's tile is on the map. One off it (something that got past the map's edge:
    /// a multiplayer crash on Hell's Highways, 0.9.2) isn't drawn, and is reported once, by its
    /// class and where it is, so what put it there can be found.
    /// </summary>
    bool OnMap(Entities.Actors.Actor actor, int tileX, int tileY)
    {
        if (map.InMap(tileX, tileY))
            return true;
        actor.RuntimeFlags &= ~ObjFlags.Visible;
        if (reportedOffMap.Count < 64 && reportedOffMap.Add(actor))
            Console.WriteLine($"Warning: {actor.Name} (state {actor.CurrentState?.StateName}) is off the map at tile ({tileX}, {tileY}), x {actor.X} y {actor.Y}; not drawn.");
        return false;
    }

    /// <summary>
    /// A thing's height on screen: its Z, and on another story than the player's that story's
    /// height over (or under) the player's floor, hidden pixel by pixel (RenderState.Depth)
    /// </summary>
    internal void PlaceOnStory(VisibleObject vis, Entities.Actors.Actor actor)
    {
        vis.Z = actor.Z;
        if (actor.Story != 0 && actor.Story != map.Story)
        {
            vis.Z += (actor.Story - map.Story) * GameConstants.TextureSize;
            vis.OffStory = true;
        }
    }

    /// <summary>Whether the level has things off the player's story: the frame needs RenderState.Depth</summary>
    internal bool AnyOffStory()
    {
        foreach (var actor in map.GetActors())
            if (actor.Story != 0 && actor.Story != map.Story && !actor.IsRemoved)
                return true;
        return false;
    }

    internal void DrawPlayerWeapon()
    {
        if (session.GameState.VictoryFlag)
        {
            // The death cam's banner, on whichever frame T_DeathCam has it (TNT1 is the "off" half of its flash)
            if (session.Player.CurrentState?.StateName == PlayerPawn.DeathCamState
                && hooks.DeathCamSprite()?.CurrentState is { Sprite.Length: > 0 } state && state.Sprite != "TNT1")
                scaler.SimpleScaleShape(render.ViewWidth / 2, $"{state.Sprite}{state.FrameLetter}0", render.ViewHeight + 1);
            return;
        }

        // Only in the player's own view, not from behind them
        if (!session.Camera.OnPlayer || session.Camera.Chasing)
            return;

        // The frame the weapon's states are on (Gameplay/WeaponInHand.cs), between the layers
        // behind it and those in front (Gameplay/WeaponLayers.cs)
        var weapon = session.PlayerState.WeaponSprite;
        var layers = session.PlayerState.Weapon != null ? weapon?.Layers : null;
        DrawLayers(layers, behind: true);
        if (hooks.WeaponShapeName() is { } shape)
            DrawInHand(shape, weapon, layers?.Main);
        DrawLayers(layers, behind: false);

        hooks.DrawCrosshair?.Invoke();

        // id's "DEMO" over the view while a demo plays or records; a game without that sprite
        // (Blake Stone's never drew one) shows none
        if ((session.DemoPlayback || session.DemoRecord) && hooks.SpriteExists(DemoSprite))
            scaler.SimpleScaleShape(render.ViewWidth / 2, DemoSprite, render.ViewHeight + 1);
    }

    // The weapon in hand's layers numbered below it, or above, lowest first (TNT1: nothing to see)
    void DrawLayers(Gameplay.WeaponLayers? layers, bool behind)
    {
        if (layers == null)
            return;
        foreach (var layer in layers.All)
            if (layer.Number < Gameplay.WeaponLayers.Weapon == behind
                && layer.Sprite.CurrentState is { Sprite.Length: > 0 } state && state.Sprite != "TNT1")
                DrawInHand(state.ShapeName(0), layer.Sprite, layer);
    }

    // One picture in the player's hands, in the light of their tile but not faded: it's at arm's
    // length. Scaled by game-info weapon-scale, it still stands on the view's bottom edge (less any
    // weapon-bob, and lower while it's being put away or brought up: A_Lower, A_Raise), moved
    // where its layer says.
    void DrawInHand(string shape, Entities.Actors.Actor? sprite, Gameplay.LayerPlacement? at)
    {
        int height = (int)((render.ViewHeight + 1) * hooks.WeaponScale());
        int across = render.ViewWidth / 2, down = ((render.ViewHeight + 1) >> 1) - (height >> 1);
        if (at?.NoBob != true)
        {
            across += weaponBob.Across(render.ViewHeight);
            down += weaponBob.Drop(render.ViewHeight);
        }
        if (at?.NoLower != true)
            down += session.PlayerState.WeaponLowered * height / Gameplay.WeaponInHand.LoweredFully;
        if (at != null)
        {
            across += LayerPixels(at.X, height);
            down += LayerPixels(at.Y, height);
        }
        scaler.SimpleScaleShape(across, shape, height,
            sprite != null && Lighting.IsBright(sprite) ? Lighting.NoShade : lighting.LightAt(map.TileIndexOrNone(session.Player.TileX, session.Player.TileY), session.Player.X, session.Player.Y),
            down, at?.Mirror == true);
    }

    /// <summary>A layer's distance in the weapon's texels as screen pixels, for a weapon drawn so many high (64 texels)</summary>
    internal static int LayerPixels(double texels, int height) =>
        (int)Math.Round(Math.Clamp(texels, -4096, 4096) * height / GameConstants.TextureSize);
}
