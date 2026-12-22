using PFWolf.Entities.Actors;
using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What picking items up needs from the game</summary>
/// <param name="PlayPlayerSound">A sound the acting player makes (the item's pickup sound)</param>
/// <param name="HasWeaponFrom">Deathmatch: whether the player already has the weapon a pickup gives</param>
/// <param name="ItemRespawn">Deathmatch: whether items taken come back (the game's rules)</param>
/// <param name="QueueItemRespawn">Deathmatch: brings an item taken back a while later</param>
/// <param name="Taken">An item's been taken, by the acting player (Heist's loot: Gameplay/MatchModes)</param>
/// <param name="MayTake">Whether the scripts let the acting player take an item (game.ontrypickup)</param>
/// <param name="PickedUp">The acting player's taken an item, which gave so much if it gives an amount (game.onpickup)</param>
internal sealed record PickupHooks(
    Action<string> PlayPlayerSound,
    Func<Weapon, bool> HasWeaponFrom,
    Func<bool> ItemRespawn,
    Action<Inventory> QueueItemRespawn,
    Action<Inventory>? Taken = null,
    Func<Inventory, bool>? MayTake = null,
    Action<Inventory, int?>? PickedUp = null);

/// <summary>
/// The acting player picking up an item they walk over: unless their class may not, or they
/// can't take it (health at 100, a key already held), it gives what it gives, plays its sound,
/// shows its message and flash, counts as treasure, and goes -- or in deathmatch stays (a
/// weapon) or comes back later. With a game-info weapon-limit, a weapon there's no room for stays
/// on the floor, and SwapWeapon puts one down for it.
/// </summary>
internal sealed class Pickups(
    MapManager map,
    VideoManager video,
    HudMessageManager hudMessages,
    PlayerClassRules classes,
    PlayerStats stats,
    PlayerWeapons weapons,
    GameSession session,
    PickupHooks hooks)
{
    internal void GetBonus(Inventory builtActor)
    {
        // No room for another weapon (game-info weapon-limit): only the use key swaps for it
        if (!IsForPlayer(builtActor) || builtActor is Weapon weapon && weapons.NoRoomFor(weapon))
            return;

        // A script may keep it on the floor (game.ontrypickup)
        if (hooks.MayTake?.Invoke(builtActor) == false)
            return;

        Take(builtActor);
    }

    // Whether an item's there for the acting player at all, whatever they're carrying
    bool IsForPlayer(Inventory item)
    {
        if (session.PlayState == PlayState.Died || item.Properties.Count == 0)
            return false;

        // An item for other player classes stays on the floor
        if (!classes.PlayerClassCanPickUp(item.Name))
            return false;

        // Deathmatch: a weapon stays where it is, so it's only for a player without it yet
        return !(session.GameMode.KeepsItems() && item is Weapon weapon && hooks.HasWeaponFrom(weapon));
    }

    /// <summary>
    /// The weapon the use key would swap for (game-info weapon-limit): the nearest of the items the
    /// acting player is at (nearest first) that's for them and there's no room for; else null
    /// </summary>
    internal Weapon? WeaponWithoutRoom(IEnumerable<Inventory> items) =>
        items.OfType<Weapon>().FirstOrDefault(weapon => weapons.NoRoomFor(weapon) && IsForPlayer(weapon));

    /// <summary>
    /// Puts down the weapon in hand (PlayerWeapons.WeaponToSwap) and takes this one, in hand. The one
    /// put down lies where this one did, with the rounds that were loaded in it. One that has no
    /// picture on the floor is gone, and so is any in the modes whose weapons stay on the map for
    /// everyone (they'd pile up): their loaded rounds go back to the player's ammo. False when
    /// nothing could be swapped, or a script kept the weapon where it is.
    /// </summary>
    internal bool SwapWeapon(Weapon pickup)
    {
        if (!weapons.NoRoomFor(pickup) || !IsForPlayer(pickup) || weapons.WeaponToSwap() is not { } old
            || hooks.MayTake?.Invoke(pickup) == false)
            return false;

        int tilex = (int)pickup.Position.X, tiley = (int)pickup.Position.Y, story = map.StoryOf(pickup);
        int rounds = weapons.GiveUpWeapon(old);
        if (session.GameMode.KeepsItems() || !weapons.CanBeDropped(old))
        {
            if (rounds > 0)
                weapons.GiveAmmo(weapons.WeaponAmmoType(old)!, rounds);
        }
        else if (map.SpawnThing(tilex, tiley, new Assets.MapActorTranslation { Class = old }, countKill: false, story: story) is { } dropped)
            PlayerWeapons.SetDroppedRounds(dropped, rounds);

        Take(pickup);
        weapons.TakeInHand(PlayerWeapons.GivenWeapons(pickup)[0]);
        return true;
    }

    /// <summary>
    /// The drop weapon key: puts the weapon in hand down where the player stands, with the rounds
    /// loaded in it, and takes up the best one left. Not in the modes whose weapons stay on the map
    /// for everyone. False when it stays in hand (PlayerWeapons.WeaponToDrop).
    /// </summary>
    /// <param name="whateverTheLimit">Asked by a script: with no weapon-limit too, or one that has no drop key</param>
    internal bool DropWeapon(bool whateverTheLimit = false)
    {
        if (session.GameMode.KeepsItems() || weapons.WeaponToDrop(whateverTheLimit) is not { } old
            || map.SpawnThing(session.Player.TileX, session.Player.TileY, new Assets.MapActorTranslation { Class = old }, countKill: false,
                story: map.Story) is not { } dropped)
            return false;

        PlayerWeapons.SetDroppedRounds(dropped, weapons.GiveUpWeapon(old));
        PlayerWeapons.SetDroppedBy(dropped, session.PlayerState);
        weapons.TakeUpBest();
        return true;
    }

    // Gives the acting player an item and takes it off the floor, if there's anything in it for them
    void Take(Inventory builtActor)
    {
        // An item the player can't take (health at 100 or above a health item's
        // health.takenbelow, a key already held) stays on the floor, unless it's flagged
        // ALWAYSPICKUP.
        int? given = null;
        if (builtActor.Properties.TryGetValue("inventory.amount", out var amount))
        {
            given = PickupAmount(builtActor, Convert.ToInt32(amount));
            if (!stats.TryApplyInventory(builtActor, given.Value) && !builtActor.HasFlag("INVENTORY.ALWAYSPICKUP"))
                return;
        }

        if (builtActor.HasFlag("COUNTITEM"))
        {
            session.GameState.TreasureCount++;
            session.GameState.PointsCount += MapManager.ItemWorth(builtActor);
        }

        builtActor.RunState("Pickup");

        if (builtActor.Properties.TryGetValue("inventory.pickupsound", out var pickupSound))
        {
            hooks.PlayPlayerSound(pickupSound?.ToString() ?? "");
            stats.GrinAtPickup(builtActor, pickupSound?.ToString());
        }

        // Shown over the view in the item's message style (hud-messages.yaml), or game-info's for
        // pickups; %a in it is how much it gave
        if (builtActor.Properties.TryGetValue("inventory.pickupmessage", out var pickupMessage))
        {
            builtActor.Properties.TryGetValue("inventory.pickupmessagestyle", out var pickupMessageStyle);
            if (session.ActingIsLocal)
                hudMessages.Show(HudMessageKind.Pickup, pickupMessage?.ToString(), pickupMessageStyle?.ToString(),
                    given is { } count ? new Dictionary<char, string> { ['a'] = count.ToString() } : null);
        }

        if (session.ActingIsLocal)
            video.StartBonusFlash();

        hooks.Taken?.Invoke(builtActor);
        hooks.PickedUp?.Invoke(builtActor, given);

        // Deathmatch (Gameplay/Deathmatch.cs): a weapon stays for everyone else, and anything
        // else comes back a while after it's taken
        if (session.GameMode.KeepsItems() && builtActor is Weapon)
            return;
        if (session.GameMode.KeepsItems() && hooks.ItemRespawn())
            hooks.QueueItemRespawn(builtActor);

        //check.ShapeNum = "";                   // remove from list
        map.RemoveActor(builtActor);
    }

    /// <summary>
    /// How much an item gives: its `inventory.randomamount` [min, max] when it has one (Blake
    /// Stone's charge pack, 1 to 8 units), from the game's random table; else its amount
    /// </summary>
    internal int PickupAmount(Inventory item, int amount)
    {
        var bounds = item.PropertyInts("inventory.randomamount");
        if (bounds.Count != 2 || bounds[1] < bounds[0])
            return amount;
        // One roll taken modulo the range's size, as bstone's 1 + (US_RndT() & 7) for 1 to 8 (the
        // roll's low bits, not its top ones: the JAM demos pick up charge packs, and DOS gives this)
        int span = bounds[1] - bounds[0] + 1;
        return bounds[0] + session.Random.RndT() % span;
    }
}
