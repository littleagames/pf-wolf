using PFWolf.Assets;
using PFWolf.Constants;
using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What the player's use key needs from the game</summary>
/// <param name="PlayPlayerSound">A sound the acting player makes (a switch's)</param>
/// <param name="Dismount">Steps the player off a mounted gun they're manning: true if they were on one (Gameplay/MountedWeapons.cs)</param>
/// <param name="CompleteObjective">So many more of a level objective are done (a switch with `objective`: Gameplay/Objectives.cs)</param>
/// <param name="ExitAllowed">Whether the level can be left (its blocks-exit objectives done); saying why not if not</param>
/// <param name="ModeUse">The match mode's own use, with nothing ahead to use: true if it took the press (Prop Hunt's disguises)</param>
/// <param name="Message">Shows the acting player a message (a $NAME language key or the text)</param>
/// <param name="LeaveVehicle">Gets the player off what they're riding: true if they were riding (Gameplay/Vehicles.cs)</param>
/// <param name="VehicleHint">Riding, the use hint (getting off at a dock beside them), else null</param>
/// <param name="ExitBlock">Whether the objectives keep the level shut, and their refused message (Objectives.ExitBlock)</param>
/// <param name="ShowFacing">Keeps the facing message up (text, style): renewed each tic, it lasts while it's faced</param>
/// <param name="Unlock">Unlocks a name for good (a thrown switch's `unlock`: Gameplay/Unlocks.cs)</param>
/// <param name="ScriptUse">The scripts' use of the tile ahead (game.onuse): true if one used it, and nothing else happens</param>
/// <param name="SecretFound">A secret's been found at a tile (game.onsecret)</param>
/// <param name="MaySwitch">Whether the scripts let a switch at a tile with a tag be thrown (game.onswitch)</param>
/// <param name="MayExit">Whether the scripts let an exit ("exit" or "secret") end the level (game.onexit)</param>
/// <param name="VehicleMessage">Riding, the message kept up while a dock is beside them (vehicle.dockmessage), else null</param>
/// <param name="UseWallSound">The sound use at a wall makes (game-info rules.use-wall-sound), else null for none</param>
/// <param name="SoundPlaying">Whether a sound is still sounding, so use held down doesn't start it again over itself</param>
/// <param name="SwapWeapon">Swaps the weapon in hand for one on the floor there's no room for (game-info weapon-limit): true if it did (Pickups.SwapWeapon)</param>
/// <param name="SwapMessage">The message kept up while standing at such a weapon, and its style; null text for none</param>
internal sealed record PlayerUseHooks(
    Action<string> PlayPlayerSound,
    Func<bool> Dismount,
    Action<string, int>? CompleteObjective = null,
    Func<bool>? ExitAllowed = null,
    Func<bool>? ModeUse = null,
    Action<string>? Message = null,
    Func<bool>? LeaveVehicle = null,
    Func<string?>? VehicleHint = null,
    Func<(bool Blocked, string? Message)>? ExitBlock = null,
    Action<string, string?>? ShowFacing = null,
    Action<string>? Unlock = null,
    Func<int, int, ControlDir, bool>? ScriptUse = null,
    Action<int, int>? SecretFound = null,
    Func<int, int, ushort, bool>? MaySwitch = null,
    Func<string, bool>? MayExit = null,
    Func<string?>? VehicleMessage = null,
    Func<string?>? UseWallSound = null,
    Func<string, bool>? SoundPlaying = null,
    Func<bool>? SwapWeapon = null,
    Func<(string? Text, string? Style)>? SwapMessage = null);

/// <summary>
/// The acting player's use key: what's ahead of them -- a mapdefs use trigger, a patch's switch,
/// a switch wall, a door -- else an actor there to be used or talked to, else an item held to be
/// used that way. Also the switches themselves, mapdefs triggers, the exits and the items an
/// empty weapon slot's key uses.
/// </summary>
internal sealed class PlayerUse(
    MapManager map,
    AudioManager audio,
    InventoryManager inventory,
    Doors doors,
    LevelAI levelAI,
    TimedSwitches timedSwitches,
    GameSession session,
    PlayerUseHooks hooks)
{
    const int BitWall = GameConstants.BitWall;
    const int BitDoor = GameConstants.BitDoor;

    // How long use has been held with nothing to use or talk to
    int useHeldTics;

    /// <summary>
    /// Runs a mapdefs trigger's action. If it goes off, a secret trigger counts as found, and the
    /// trigger's tile is cleared so it can't go off again (unless it's a `repeat` one). held: use
    /// was down from before, not a fresh press (see TriggerActivation.Held).
    /// </summary>
    internal void ActivateTrigger(MapTriggerTranslation trigger, int tilex, int tiley, ControlDir dir, bool held = false)
    {
        var activation = new Entities.TriggerActivation(tilex, tiley, dir, session.Player, map.GetTag(tilex, tiley), held);
        if (!Entities.MapTriggerRegistry.Invoke(trigger.Action, activation))
            return;

        if (trigger.Secret)
        {
            session.GameState.SecretCount++;
            hooks.SecretFound?.Invoke(tilex, tiley);
        }
        if (!trigger.Repeat)
            map.SetMapSpot(tilex, tiley, 1, 0);
    }

    // A use trigger that pushes its wall (A_PushWall), which use held down still pushes
    static bool IsPushWall(MapTriggerTranslation trigger) =>
        Entities.Actors.ActorActionRegistry.Parse(trigger.Action).Name.Equals("A_PushWall", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Throws a switch wall: refused without its lock items, else it turns into its `to` wall,
    /// plays its sound and runs its actions on whatever shares its tile's tag. The other switches
    /// with its tag that are either way of the same switch flip with it (as Blake Stone's
    /// barrier switches do), without running their actions.
    /// </summary>
    internal void UseSwitch(MapSwitchTranslation wallSwitch, int tilex, int tiley, ControlDir dir)
    {
        var keys = SwitchKeys(wallSwitch);
        if (keys == null || RefusedUnlinked(wallSwitch, tilex, tiley))
            return;

        var tag = map.GetTag(tilex, tiley);
        if (hooks.MaySwitch?.Invoke(tilex, tiley, tag) == false)
            return;                 // a script leaves it be (game.onswitch)
        int id = map.TileMap[tilex, tiley] & ~BitWall;
        if (PuzzleSwitches?.Use(wallSwitch, new SwitchPuzzle(false, tilex, tiley, dir, tag, id, keys)) == true)
            return;                 // its puzzle first: a success throws it (Gameplay/PuzzleSwitches.cs)
        ThrowSwitch(wallSwitch, tilex, tiley, dir, tag, keys);
    }

    /// <summary>
    /// A `needs-link` switch at (tilex, tiley) with nothing linked to it (MapManager.IsLinked):
    /// refused with its unlinked-message and unlinked-sound, left unflipped, as bstone's
    /// ActivateWallSwitch does a barrier switch with no F8 code. True when it was refused.
    /// </summary>
    bool RefusedUnlinked(MapSwitchTranslation sw, int tilex, int tiley)
    {
        if (!sw.NeedsLink || map.IsLinked(tilex, tiley))
            return false;
        if (sw.UnlinkedSound.Length > 0)
            hooks.PlayPlayerSound(sw.UnlinkedSound);
        if (sw.UnlinkedMessage.Length > 0)
            hooks.Message?.Invoke(sw.UnlinkedMessage);
        return true;
    }

    /// <summary>Switches with a puzzle to work first (Gameplay/PuzzleSwitches.cs); none: they're thrown as ever</summary>
    internal PuzzleSwitches? PuzzleSwitches { get; set; }

    /// <summary>A switch whose puzzle was won (or whose skip item was used) thrown, as the acting player</summary>
    internal void ThrowFor(SwitchPuzzle origin, MapSwitchTranslation sw)
    {
        if (origin.Patch)
            ThrowPatchSwitch(sw, origin.X, origin.Y, origin.Dir, origin.Tag, origin.Keys);
        else
            ThrowSwitch(sw, origin.X, origin.Y, origin.Dir, origin.Tag, origin.Keys);
    }

    // A switch's action calls, run on its tag from its tile, as the acting player
    void RunActions(IReadOnlyList<string> actions, int tilex, int tiley, ControlDir dir, ushort tag)
    {
        var activation = new Entities.TriggerActivation(tilex, tiley, dir, session.Player, tag);
        foreach (var action in actions)
            Entities.MapTriggerRegistry.Invoke(action, activation);
    }

    // A switch wall thrown: its keys taken, it and its linked ones flipped, its sound and actions
    void ThrowSwitch(MapSwitchTranslation wallSwitch, int tilex, int tiley, ControlDir dir, ushort tag, List<string> keys)
    {
        var gamestate = session.GameState;
        var flipped = new List<(int X, int Y, bool Patch, int Was)>();
        if (wallSwitch.To is > 0 and < BitWall && map.GetMapData().Walls.ContainsKey(wallSwitch.To))
        {
            // flip the switch, keeping the door-side mark on a wall beside a door
            var tile = map.TileMap[tilex, tiley];
            int from = tile & ~BitWall;
            flipped.Add((tilex, tiley, false, tile));
            map.TileMap[tilex, tiley] = (ushort)(wallSwitch.To | (tile & BitWall));
            map.RestartAnimations(tilex, tiley, gamestate.TimeCount);   // a `to` wall's play-once animation starts now
            int thrown = from != wallSwitch.To ? 1 : 0;

            // and the linked ones: set to the new way, not toggled, so any out of step come back
            foreach (var (x, y) in map.TaggedTiles(tag))
            {
                var other = map.TileMap[x, y];
                int id = other & ~BitWall;
                if ((other & BitDoor) == 0 && (id == from || id == wallSwitch.To))
                {
                    if (id == from && id != wallSwitch.To && (x, y) != (tilex, tiley))
                        thrown++;
                    if ((x, y) != (tilex, tiley))
                        flipped.Add((x, y, false, other));
                    map.TileMap[x, y] = (ushort)(wallSwitch.To | (other & BitWall));
                    map.RestartAnimations(x, y, gamestate.TimeCount);
                }
            }
            timedSwitches.Thrown(wallSwitch, tilex, tiley, patch: false, from, wallSwitch.To, tag, dir);     // reset-tics: it turns back
            if (wallSwitch.Objective is { Length: > 0 } objective && thrown > 0)
                hooks.CompleteObjective?.Invoke(objective, thrown);     // a sabotage target (Gameplay/Objectives.cs)
            if (thrown > 0)
                UnlockFor(wallSwitch, tag);
        }

        if (!string.IsNullOrEmpty(wallSwitch.Sound))
            hooks.PlayPlayerSound(wallSwitch.Sound);

        var before = session.PlayState;
        RunActions(wallSwitch.Actions, tilex, tiley, dir, tag);
        RememberIfExit(before, flipped);

        // An exit that didn't go (a level objective left, a script's game.onexit) leaves its
        // switch as it was, and its key with the player: the elevator's pressed wall isn't a
        // switch, so it would never work again
        if (before == PlayState.StillPlaying && session.PlayState == PlayState.StillPlaying
            && wallSwitch.Actions.Any(LeavesLevel))
        {
            for (int i = flipped.Count - 1; i >= 0; i--)
                map.TileMap[flipped[i].X, flipped[i].Y] = (ushort)flipped[i].Was;
            return;
        }

        if (wallSwitch.TakesKey && keys.Count > 0)
            doors.TakeKeys(keys);
    }

    // A switch whose actions ended the level: how it was, for a kept hub level to have it back
    void RememberIfExit(PlayState before, List<(int X, int Y, bool Patch, int Was)> flipped)
    {
        if (before != PlayState.StillPlaying || flipped.Count == 0
            || session.PlayState is not (PlayState.Completed or PlayState.SecretLevel or PlayState.Warped))
            return;
        map.ExitSwitch.Clear();
        map.ExitSwitch.AddRange(flipped);
    }

    /// <summary>
    /// The items a switch is used with from what the player carries (its lock, and as many of its
    /// locks as it needs; none for an unlocked one), or null, refusing it, when they're short.
    /// Short of a switch that takes only some of its locks, no one key's message fits.
    /// </summary>
    internal List<string>? SwitchKeys(MapSwitchTranslation sw)
    {
        if (sw.Lock.Length == 0 && sw.Locks.Count == 0)
            return [];

        int required = sw.LocksNeeded > 0 && sw.LocksNeeded < sw.Locks.Count ? sw.LocksNeeded : sw.Locks.Count;
        var items = Doors.ItemsToOpen(inventory, sw.Lock, sw.Locks, required, out var missing);
        if (items != null)
            return items;

        var message = sw.LockMessage.Length == 0 && missing != sw.Lock && required < sw.Locks.Count
            ? "$LOCKEDSWITCH" : sw.LockMessage;
        doors.RefuseLocked(missing, sw.LockedSound, message, sw.LockMessageStyle, isSwitch: true);
        return null;
    }

    /// <summary>
    /// The switch of the patch on the wall tile (TileX, TileY) the player faces going dir, if
    /// it's on the face they press (facing east presses the west face) and usable from there
    /// </summary>
    internal MapSwitchTranslation? PatchSwitchAt(int tilex, int tiley, ControlDir dir)
    {
        int tile = map.TileMap[tilex, tiley];
        if ((tile & BitDoor) != 0 || (tile & ~BitWall) == 0)
            return null;                // open floor, a door or a moving pushwall
        int id = map.GetPatch(tilex, tiley);
        if (id == 0 || !map.GetMapData().Patches.TryGetValue(id, out var patch) || patch.Switch is not { } patchSwitch)
            return null;

        var face = dir switch
        {
            ControlDir.East => "west",
            ControlDir.West => "east",
            ControlDir.North => "south",
            _ => "north",
        };
        return patch.IsOn(face) && patchSwitch.UsableFrom(dir) ? patchSwitch : null;
    }

    /// <summary>
    /// Throws a patch's switch (patches.yaml): refused without its lock items, else it plays its
    /// sound and runs its actions on whatever shares the tile's tag, as a wall's switch does.
    /// Then, unless all its actions came to nothing (an item the player has no room for, say),
    /// a takes-key switch uses up its keys and the patch turns into its `to` patch, or comes off
    /// with `remove`; and so do the other patches with the tag that are either way of the same
    /// switch, so linked ones stay in step.
    /// </summary>
    internal void UsePatchSwitch(MapSwitchTranslation patchSwitch, int tilex, int tiley, ControlDir dir)
    {
        var keys = SwitchKeys(patchSwitch);
        if (keys == null || RefusedUnlinked(patchSwitch, tilex, tiley))
            return;

        var tag = map.GetTag(tilex, tiley);
        if (hooks.MaySwitch?.Invoke(tilex, tiley, tag) == false)
            return;                 // a script leaves it be (game.onswitch)
        if (PuzzleSwitches?.Use(patchSwitch, new SwitchPuzzle(true, tilex, tiley, dir, tag, map.GetPatch(tilex, tiley), keys)) == true)
            return;                 // its puzzle first: a success throws it (Gameplay/PuzzleSwitches.cs)
        ThrowPatchSwitch(patchSwitch, tilex, tiley, dir, tag, keys);
    }

    // A patch's switch thrown: its sound and actions, then (unless they all came to nothing) its
    // keys taken and it and its linked ones flipped
    void ThrowPatchSwitch(MapSwitchTranslation patchSwitch, int tilex, int tiley, ControlDir dir, ushort tag, List<string> keys)
    {
        if (!string.IsNullOrEmpty(patchSwitch.Sound))
            hooks.PlayPlayerSound(patchSwitch.Sound);

        var activation = new Entities.TriggerActivation(tilex, tiley, dir, session.Player, tag);
        var before = session.PlayState;
        bool wentOff = patchSwitch.Actions.Count == 0;
        foreach (var action in patchSwitch.Actions)
            wentOff |= Entities.MapTriggerRegistry.Invoke(action, activation);
        if (!wentOff)
            return;
        if (patchSwitch.TakesKey && keys.Count > 0)
            doors.TakeKeys(keys);

        int from = map.GetPatch(tilex, tiley);
        int to = patchSwitch.Remove ? 0
            : patchSwitch.To is > 0 and <= 255 && map.GetMapData().Patches.ContainsKey(patchSwitch.To) ? patchSwitch.To
            : from;
        if (to == from)
            return;

        var flipped = new List<(int X, int Y, bool Patch, int Was)>();
        void Flip(int x, int y)
        {
            flipped.Add((x, y, true, map.GetPatch(x, y)));
            map.SetPatch(x, y, (byte)to);
            map.RestartAnimations(x, y, session.GameState.TimeCount);    // a `to` patch's play-once animation starts now
        }

        Flip(tilex, tiley);
        int thrown = 1;
        foreach (var (x, y) in map.TaggedTiles(tag))
        {
            int other = map.GetPatch(x, y);
            if (other != 0 && (other == from || other == to))
            {
                if (other == from && (x, y) != (tilex, tiley))
                    thrown++;
                Flip(x, y);
            }
        }
        if (to != 0)
            timedSwitches.Thrown(patchSwitch, tilex, tiley, patch: true, from, to, tag, dir);     // reset-tics: it turns back
        if (patchSwitch.Objective is { Length: > 0 } objective)
            hooks.CompleteObjective?.Invoke(objective, thrown);         // a sabotage target (Gameplay/Objectives.cs)
        UnlockFor(patchSwitch, tag);
        RememberIfExit(before, flipped);
    }

    // A thrown switch's `unlock` name, for good (a Kilroy drawn)
    void UnlockFor(MapSwitchTranslation sw, ushort tag)
    {
        if (sw.Unlock.Length > 0 && !session.DemoPlayback)
            hooks.Unlock?.Invoke(SwitchUnlockName(sw.Unlock, session.GameState.MapOn, tag));
    }

    /// <summary>A switch's `unlock` name with {map} and {tag} filled in</summary>
    internal static string SwitchUnlockName(string pattern, string? mapName, ushort tag) =>
        pattern.Replace("{map}", mapName ?? "", StringComparison.OrdinalIgnoreCase)
            .Replace("{tag}", tag.ToString(), StringComparison.OrdinalIgnoreCase).Trim();

    /// <summary>
    /// As the level starts afresh: each switch (a wall's or a patch's) with `unlock` and
    /// `unlocked-to` whose name is unlocked already is shown as its unlocked-to wall or patch;
    /// returns the objectives they're each one done of (Objectives.CountLevel's doneBefore).
    /// Midnight Assault's Kilroys drawn in an earlier game, "Kilroy was here".
    /// </summary>
    internal List<string> ShowUnlockedSwitches(Func<string, bool> unlocked)
    {
        var done = new List<string>();
        var data = map.GetMapData();
        var mapName = session.GameState.MapOn;
        for (int y = 0; y < map.MapHeight; y++)
            for (int x = 0; x < map.MapWidth; x++)
            {
                int tile = map.TileMap[x, y];
                if (tile != 0 && (tile & BitDoor) == 0 && data.Walls.TryGetValue(tile & ~BitWall, out var wall)
                    && wall.Switch is { Unlock.Length: > 0, UnlockedTo: > 0 and < BitWall } wallSwitch
                    && data.Walls.ContainsKey(wallSwitch.UnlockedTo) && unlocked(SwitchUnlockName(wallSwitch.Unlock, mapName, map.GetTag(x, y))))
                {
                    map.TileMap[x, y] = (ushort)(wallSwitch.UnlockedTo | (tile & BitWall));
                    if (wallSwitch.Objective.Length > 0)
                        done.Add(wallSwitch.Objective);
                }
                if (map.GetPatch(x, y) is var id and > 0 && data.Patches.TryGetValue(id, out var patch)
                    && patch.Switch is { Unlock.Length: > 0, UnlockedTo: > 0 and <= 255 } patchSwitch
                    && data.Patches.ContainsKey(patchSwitch.UnlockedTo) && unlocked(SwitchUnlockName(patchSwitch.Unlock, mapName, map.GetTag(x, y))))
                {
                    map.SetPatch(x, y, (byte)patchSwitch.UnlockedTo);
                    if (patchSwitch.Objective.Length > 0)
                        done.Add(patchSwitch.Objective);
                }
            }
        return done;
    }

    /// <summary>
    /// A_Exit ends the level, going to the secret level when the player stands on the floors'
    /// secret-exit code (as the elevator always did); A_SecretExit always goes to the secret
    /// level. Either waits for the sound just played (the switch's) to finish first, once the
    /// level loop has drawn the thrown switch (AudioManager.HoldLastSound).
    /// </summary>
    internal bool ExitAction(bool secret)
    {
        // Not while a level objective the exits wait for has any left (Gameplay/Objectives.cs)
        if (hooks.ExitAllowed?.Invoke() == false)
            return false;

        var player = session.Player;
        bool toSecret = secret || map.MapSpot(player.TileX, player.TileY, 0) == map.Floors.SecretExitTile;
        if (hooks.MayExit?.Invoke(toSecret ? "secret" : "exit") == false)
            return false;           // a script keeps the level going (game.onexit)
        session.PlayState = toSecret ? PlayState.SecretLevel : PlayState.Completed;

        audio.HoldLastSound();
        return true;
    }

    /// <summary>
    /// Each tic: the facing message of the use trigger on the tile the player faces (its
    /// `facing-message`, Midnight Assault's "Press Use to Exit Level"), kept up while they face
    /// it. An exit (A_Exit, A_SecretExit) the objectives keep shut says why instead, with its
    /// refused message ("2 items left to sabotage to exit level."), as the original's
    /// CheckFacingTile. Else the `usemessage` of the actor the use key would use (in its
    /// `usemessage.style`; not on a state its usehint.except names): the beaten Commander's
    /// "Press Use to apprehend the Commander". Else, with nothing ahead that use works, the weapon on
    /// the floor there's no room for (game-info weapon-limit). Only for the local player, alive and not riding.
    /// </summary>
    internal void ShowFacingMessage()
    {
        if (!session.ActingIsLocal || session.Player is not { } player || session.PlayerState.Health <= 0
            || hooks.ShowFacing == null)
            return;
        if (session.PlayerState.Vehicle != null)
        {
            // riding, only getting off: the vehicle's dock message while a dock's beside them
            if (hooks.VehicleMessage?.Invoke() is { Length: > 0 } dock)
                hooks.ShowFacing(dock, null);
            return;
        }
        if (FacingMessage(player) is ({ Length: > 0 } text, var style))
            hooks.ShowFacing(text, style is { Length: > 0 } ? style : null);
    }

    /// <summary>The facing message there is now, and its style (see ShowFacingMessage); null text for none</summary>
    internal (string? Text, string? Style) FacingMessage(Entities.Actors.Actor player)
    {
        var (x, y, dir) = FacingTile(player);
        if (map.InMap(x, y) && map.GetTrigger(x, y) is { IsWalkOver: false, FacingMessage.Length: > 0 } trigger)
            return (FacingText(trigger, hooks.ExitBlock?.Invoke() ?? (false, null)), trigger.FacingStyle);
        if (UsableActor() is { } actor && !OnExceptedState(actor)
            && actor.Properties.TryGetValue("usemessage", out var message) && message?.ToString() is { Length: > 0 } text)
            return (text, actor.Properties.TryGetValue("usemessage.style", out var style) ? style?.ToString() : null);
        if (hooks.SwapMessage != null && !WorksAhead(x, y, dir) && UsableActor() == null)
            return hooks.SwapMessage();
        return (null, null);
    }

    // Whether use works something on the tile ahead (a trigger, a switch or a door), before anything
    // the player's standing at. Not a pushwall: the message going away there would give the secret away
    bool WorksAhead(int x, int y, ControlDir dir)
    {
        if (!map.InMap(x, y))
            return false;
        int tile = map.TileMap[x, y];
        return (tile & BitDoor) != 0 || map.GetTrigger(x, y) is { IsWalkOver: false } trigger && !IsPushWall(trigger) || PatchSwitchAt(x, y, dir) != null
            || map.GetMapData().Walls.TryGetValue(tile & ~BitWall, out var wall) && wall.Switch is { } wallSwitch && wallSwitch.UsableFrom(dir);
    }

    /// <summary>
    /// What a use trigger's facing message says: its own, or for an exit the objectives keep shut
    /// their refused message (nothing if they have none)
    /// </summary>
    internal static string? FacingText(MapTriggerTranslation trigger, (bool Blocked, string? Message) exitBlock)
    {
        var action = trigger.Action.TrimStart();
        bool exit = action.StartsWith("A_Exit", StringComparison.OrdinalIgnoreCase)
            || action.StartsWith("A_SecretExit", StringComparison.OrdinalIgnoreCase);
        return exit && exitBlock.Blocked ? exitBlock.Message : trigger.FacingMessage;
    }

    // An action call that leaves the level: A_Exit, A_SecretExit or A_ChangeMap
    static bool LeavesLevel(string action)
    {
        var name = action.Trim();
        int paren = name.IndexOf('(');
        if (paren >= 0)
            name = name[..paren].TrimEnd();
        return name.Equals("A_Exit", StringComparison.OrdinalIgnoreCase)
            || name.Equals("A_SecretExit", StringComparison.OrdinalIgnoreCase)
            || name.Equals("A_ChangeMap", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The tile the player faces, by the nearest of the four directions, and that direction</summary>
    internal static (int X, int Y, ControlDir Dir) FacingTile(Entities.Actors.Actor player)
    {
        const int ANGLES = GameConstants.Angles;
        if (player.Angle < ANGLES / 8 || player.Angle > 7 * ANGLES / 8)
            return (player.TileX + 1, player.TileY, ControlDir.East);
        if (player.Angle < 3 * ANGLES / 8)
            return (player.TileX, player.TileY - 1, ControlDir.North);
        if (player.Angle < 5 * ANGLES / 8)
            return (player.TileX - 1, player.TileY, ControlDir.West);
        return (player.TileX, player.TileY + 1, ControlDir.South);
    }

    internal void PressUse()
    {
        var playerinput = session.PlayerInput;
        var player = session.Player;
        int cmdtile;

        // Nothing's used with something latched on (Gameplay/Latching.cs)
        if (session.PlayerState.Latch != null)
            return;

        // find which cardinal direction the player is facing
        var (checkx, checky, dir) = FacingTile(player);

        // Manning a mounted gun, a fresh press (not while firing) steps them off it (Gameplay/MountedWeapons.cs)
        if (!playerinput.IsHeld(ButtonType.Use) && !playerinput.IsPressed(ButtonType.Attack) && hooks.Dismount())
        {
            playerinput.SetHeld(ButtonType.Use, true);
            return;
        }

        // Riding, use works a door ahead, else gets them off beside them, and does nothing else
        // (Gameplay/Vehicles.cs)
        if (session.PlayerState.Vehicle != null)
        {
            if (!playerinput.IsHeld(ButtonType.Use))
            {
                playerinput.SetHeld(ButtonType.Use, true);
                if (map.InMap(checkx, checky) && map.TileMap[checkx, checky] is var door && (door & BitDoor) != 0)
                    doors.OperateDoor(door & ~BitDoor);
                else
                    hooks.LeaveVehicle?.Invoke();
            }
            return;
        }

        // A fresh press: a script may use the tile ahead itself (game.onuse), and then nothing else is
        if (!playerinput.IsHeld(ButtonType.Use) && hooks.ScriptUse?.Invoke(checkx, checky, dir) == true)
        {
            playerinput.SetHeld(ButtonType.Use, true);
            ResetUseHeld();
            return;
        }

        cmdtile = map.TileMap[checkx, checky];
        ThudAtWall(cmdtile);
        if (map.GetTrigger(checkx, checky) is { IsWalkOver: false } trigger)
        {
            //
            // mapdefs use trigger (a pushable wall): once a press, not every frame use is held,
            // for one that stays (`repeat`: a ladder). But use held down still pushes a pushwall
            // it comes to, as vanilla's Cmd_Use did (sliding along the walls searching for
            // secrets), only quietly: a one-way one's refusal and a blocked one's sound are
            // for a fresh press
            //
            ResetUseHeld();
            bool held = playerinput.IsHeld(ButtonType.Use);
            if (held && (trigger.Repeat || !IsPushWall(trigger)))
                return;
            playerinput.SetHeld(ButtonType.Use, true);
            ActivateTrigger(trigger, checkx, checky, dir, held);
            return;
        }
        if (!playerinput.IsHeld(ButtonType.Use) && PatchSwitchAt(checkx, checky, dir) is { } patchSwitch)
        {
            //
            // use a patch that's a switch (patches.yaml), over the wall's own
            //
            playerinput.SetHeld(ButtonType.Use, true);
            UsePatchSwitch(patchSwitch, checkx, checky, dir);
        }
        // A wall beside a door keeps its id under BitWall; a moving pushwall's tiles are bare BitWall
        else if (!playerinput.IsHeld(ButtonType.Use) && (cmdtile & BitDoor) == 0
            && map.GetMapData().Walls.TryGetValue(cmdtile & ~BitWall, out var switchWall)
            && switchWall.Switch is { } wallSwitch && wallSwitch.UsableFrom(dir))
        {
            //
            // use a switch (a mapdefs wall with a switch, such as the elevator's)
            //
            playerinput.SetHeld(ButtonType.Use, true);
            UseSwitch(wallSwitch, checkx, checky, dir);
        }
        else if (!playerinput.IsHeld(ButtonType.Use) && (cmdtile & BitDoor) != 0)
        {
            playerinput.SetHeld(ButtonType.Use, true);
            doors.OperateDoor(cmdtile & ~BitDoor);
        }
        else
        {
            // Nothing ahead to use: the match mode's own use (a Prop Hunt disguise), else use an
            // actor that's there to be used (its Use state), else talk to whoever's there
            // (BlakeMonster.TalkTo), else swap for the weapon at their feet (weapon-limit), else held
            // long enough, use an item that's used that way (Planet Strike's fission detonator)
            if (hooks.ModeUse?.Invoke() == true || TryUseActor() || levelAI.TryTalk() || TrySwapWeapon())
                ResetUseHeld();
            else
                UseHeldItem();
            return;
        }
        ResetUseHeld();
    }

    /// <summary>
    /// Use at a wall (any, a switch or a pushwall too, not a door; tile the faced tile's) makes
    /// the game-info rules.use-wall-sound, each tic it's held, unless the last is still sounding:
    /// bstone's Cmd_Use, whatever else the press does there
    /// </summary>
    internal void ThudAtWall(int tile)
    {
        if (tile == 0 || (tile & BitDoor) != 0 || hooks.UseWallSound?.Invoke() is not { Length: > 0 } sound)
            return;
        if (hooks.SoundPlaying?.Invoke(sound) == true)
            return;
        hooks.PlayPlayerSound(sound);
    }

    /// <summary>
    /// The use key pressed facing an actor with a Use state (actordefs), within a tile and a half
    /// and half a right angle either side of straight ahead, or on the player's own tile: it goes
    /// to that state (a prisoner's could be A_SetFaction("allies", "follow"); a log book opens).
    /// An enemy only while it lives and isn't going after someone; scenery any time it has one.
    /// </summary>
    internal bool TryUseActor()
    {
        var playerinput = session.PlayerInput;
        if (playerinput.IsHeld(ButtonType.Use) || UsableActor() is not { } chosen)
            return false;
        playerinput.SetHeld(ButtonType.Use, true);
        // Its Use state's actions are this player's, even run on its own think a tic later
        chosen.UsedBy = session.Player;
        chosen.SetState("Use");
        return true;
    }

    // A fresh press swaps, once: held on, the weapon just put down would be next
    bool TrySwapWeapon()
    {
        var playerinput = session.PlayerInput;
        if (playerinput.IsHeld(ButtonType.Use) || hooks.SwapWeapon?.Invoke() != true)
            return false;
        playerinput.SetHeld(ButtonType.Use, true);
        return true;
    }

    /// <summary>The actor the use key would use now (see TryUseActor), or null</summary>
    internal Entities.Actors.Actor? UsableActor()
    {
        const int ANGLES = GameConstants.Angles;
        var player = session.Player;
        const long Reach = MapConstants.TileGlobal * 3 / 2;
        Entities.Actors.Actor? chosen = null;
        long best = Reach;
        foreach (var actor in map.GetActors())
        {
            if (actor.IsRemoved || actor is Entities.Actors.PlayerPawn || !actor.ResolvedStates.ContainsKey("Use"))
                continue;
            // The gun the player's manning stands on their tile; use steps them off it instead
            if (actor == session.PlayerState.Mount)
                continue;
            if (actor is Entities.Actors.Monster && (!actor.RuntimeFlags.Has(ObjFlags.Shootable)
                || actor.RuntimeFlags.Has(ObjFlags.AttackMode)))
                continue;

            long dx = actor.X - player.X, dy = player.Y - actor.Y;     // y grows southward
            long dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (dist >= best)
                continue;

            bool underfoot = actor.TileX == player.TileX && actor.TileY == player.TileY;
            int toward = (int)((Math.Atan2(dy, dx) + Math.PI * 2) % (Math.PI * 2) / (Math.PI * 2) * ANGLES);
            int off = Math.Abs(player.Angle - toward) % ANGLES;
            if (!underfoot && Math.Min(off, ANGLES - off) > ANGLES / 8)
                continue;

            (chosen, best) = (actor, dist);
        }
        return chosen;
    }

    /*
    =============================================================================

    USE HINTS

    What the use key would do, shown as a hint (statusbar.yaml use-hint draws it by name:
    Midnight Assault's indicators, CheckFacingTile). Looked for as the use key looks: a use
    trigger on the tile the player faces (its `hint`), a patch on it, the wall itself, then an
    actor there to be used (its `usehint`, but not on a state its `usehint.except` names: an
    emptied uniform rack). A patch or wall that's a switch only gives its hint from a side it
    can be used from. Last, the weapon in hand's `weapon.backhint` while an enemy
    in its reach is unaware with its back turned (Gameplay/PlayerAttacks.cs BackstabTarget), or
    its `weapon.facehint` while one faces the player (Midnight Assault's stealth kill and papers).

    =============================================================================
    */

    // On a state its `usehint.except` names (one, or a list): a radio already listened to, an
    // empty uniform rack, which can still be used but give no hint
    static bool OnExceptedState(Entities.Actors.Actor actor)
    {
        if (actor.CurrentState?.StateName is not { } state || !actor.Properties.TryGetValue("usehint.except", out var except) || except == null)
            return false;
        var names = except is IEnumerable<object> list ? list.Select(o => o?.ToString() ?? "")
            : except.ToString()!.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return names.Any(name => name.Equals(state, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The hint the use key's target gives now (see USE HINTS), or null for none</summary>
    internal string? UseHint(PlayerAttacks? attacks)
    {
        var player = session.Player;
        if (player == null || session.PlayerState.Health <= 0 || session.PlayerState.Latch != null)
            return null;
        if (session.PlayerState.Vehicle != null)
            return hooks.VehicleHint?.Invoke();       // riding, only getting off (Gameplay/Vehicles.cs)

        string? hint = null;
        var (x, y, dir) = FacingTile(player);
        if (map.InMap(x, y))
        {
            int tile = map.TileMap[x, y];
            var data = map.GetMapData();
            if (map.GetTrigger(x, y) is { IsWalkOver: false, Hint.Length: > 0 } trigger)
                hint = trigger.Hint;
            else if ((tile & BitDoor) == 0 && (tile & ~BitWall) != 0 && map.GetPatch(x, y) is var id and > 0
                && data.Patches.TryGetValue(id, out var patch) && patch.Hint.Length > 0
                && (patch.Switch == null || PatchSwitchAt(x, y, dir) != null))
                hint = patch.Hint;
            else if ((tile & BitDoor) == 0 && data.Walls.TryGetValue(tile & ~BitWall, out var wall) && wall.Hint.Length > 0
                && (wall.Switch == null || wall.Switch.UsableFrom(dir)))
                hint = wall.Hint;
        }
        if (hint == null && UsableActor() is { } actor && actor.Properties.TryGetValue("usehint", out var usehint)
            && usehint?.ToString() is { Length: > 0 } actorHint && !OnExceptedState(actor))
            hint = actorHint;

        if (attacks != null && session.PlayerState.Weapon is { } weapon)
        {
            if (inventory.GetStringProperty(weapon, "weapon.backhint") is { Length: > 0 } back && attacks.BackstabTarget() != null)
                hint = back;
            else if (inventory.GetStringProperty(weapon, "weapon.facehint") is { Length: > 0 } face && attacks.FacingTarget() != null)
                hint = face;
        }
        return hint;
    }

    /// <summary>
    /// An empty weapon slot's key uses an item held for that slot (`inventory.useslot`,
    /// `inventory.use`). With none held, the slot's item class says so if it has an
    /// `inventory.usenone` message (Midnight Assault's "You do not have any medkits.")
    /// </summary>
    internal void UseSlotItem(int slot)
    {
        if (HeldUsableItem(item => inventory.GetIntProperty(item, "inventory.useslot", -1) == slot) is { } action)
            UseItemAction(action);
        else if (NoneHeldMessage(slot) is { } message)
            hooks.Message?.Invoke(message);
    }

    /// <summary>
    /// The `inventory.usenone` message of the item class a slot's key uses, if it has one; else,
    /// when the player has no weapon in that slot at all, a `weapon.notheld` message of one of the
    /// slot's weapons (End of Destiny's "You don't have this weapon"). A weapon held but out of
    /// ammo says nothing.
    /// </summary>
    internal string? NoneHeldMessage(int slot) =>
        inventory.GetClassesDerivedFrom("Inventory")
            .Where(item => inventory.GetIntProperty(item, "inventory.useslot", -1) == slot)
            .Select(item => inventory.GetStringProperty(item, "inventory.usenone"))
            .FirstOrDefault(message => !string.IsNullOrEmpty(message))
        ?? NotHeldMessage(slot);

    string? NotHeldMessage(int slot)
    {
        var inSlot = inventory.GetClassesDerivedFrom("Weapon")
            .Where(weapon => inventory.GetIntProperty(weapon, "weapon.slot", -1) == slot).ToList();
        if (inSlot.Any(inventory.Has))
            return null;
        return inSlot.Select(weapon => inventory.GetStringProperty(weapon, "weapon.notheld"))
            .FirstOrDefault(message => !string.IsNullOrEmpty(message));
    }

    /// <summary>
    /// Use held with nothing ahead to use or talk to: every `inventory.useholdtics` tics of it,
    /// an item held with that property is used (bstone drops the fission detonator this way,
    /// every 60 tics)
    /// </summary>
    internal void UseHeldItem()
    {
        int hold = 0;
        if (HeldUsableItem(item => (hold = inventory.GetIntProperty(item, "inventory.useholdtics", 0)) > 0) is not { } action)
        {
            useHeldTics = 0;
            return;
        }
        useHeldTics += (int)session.Tics;
        if (useHeldTics < hold)
            return;
        useHeldTics = 0;
        UseItemAction(action);
    }

    internal void ResetUseHeld() => useHeldTics = 0;

    /// <summary>The `inventory.use` action of the first item held that matches</summary>
    internal string? HeldUsableItem(Func<string, bool> match)
    {
        foreach (var (item, count) in inventory.Items.ToList())
            if (count > 0 && match(item) && inventory.GetStringProperty(item, "inventory.use") is { Length: > 0 } action)
                return action;
        return null;
    }

    void UseItemAction(string action)
    {
        var player = session.Player;
        Entities.MapTriggerRegistry.Invoke(action,
            new Entities.TriggerActivation(player.TileX, player.TileY, PlayerMovement.FacingDir(player.Angle), player, 0));
    }
}
