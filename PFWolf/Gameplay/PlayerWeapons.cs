using PFWolf.Enums;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>What the player's weapons need from the game</summary>
/// <param name="UseSlotItem">An empty slot's key: uses an item held for that slot (Planet Strike's fission detonator)</param>
/// <param name="Switching">Game-info weapon-switching; Wolf3D's way when null</param>
/// <param name="ShowMessage">Shows a message (text or $KEY, style or null) to the acting player</param>
/// <param name="Limit">Game-info weapon-limit; none when null</param>
internal sealed record PlayerWeaponsHooks(
    Action<int> UseSlotItem,
    Func<Assets.WeaponSwitchingInfo>? Switching = null,
    Action<string, string?>? ShowMessage = null,
    Func<Assets.WeaponLimitInfo>? Limit = null);

/// <summary>
/// The acting player's weapons as inventory: picking one by slot or next/previous, what a shot
/// costs, the best one held, giving weapons and ammo, a weapon's charge, and the status bar's
/// weapon, ammo and charge.
///
/// Everything about a weapon comes from its actordefs class (weapons.yaml): `weapon.slot`
/// and `weapon.selectionorder` (lower is better) order and rank them, `weapon.ammotype1`/
/// `weapon.ammouse1` say what a shot costs, `attacksound` and `inventory.icon` are its
/// sound and status bar pic, and its Ready state's sprite is drawn in the view.
/// </summary>
internal sealed class PlayerWeapons(
    InventoryManager inventory,
    GraphicManager graphics,
    StatusBarDrawing statusBar,
    GameSession session,
    PlayerWeaponsHooks hooks)
{
    // The weapon slot keys, indexed by slot number (`weapon.slot` 0-9, 1-4 for Wolf3D's four).
    private static readonly ButtonType[] SlotButtons =
    [
        ButtonType.Slot0, ButtonType.Slot1, ButtonType.Slot2, ButtonType.Slot3, ButtonType.Slot4,
        ButtonType.Slot5, ButtonType.Slot6, ButtonType.Slot7, ButtonType.Slot8, ButtonType.Slot9,
    ];

    /// <summary>Game-info weapon-switching (Wolf3D's way when the game has none)</summary>
    internal Assets.WeaponSwitchingInfo Switching => hooks.Switching?.Invoke() ?? DefaultSwitching;

    static readonly Assets.WeaponSwitchingInfo DefaultSwitching = new();

    /// <summary>Game-info weapon-limit (none when the game has none)</summary>
    internal Assets.WeaponLimitInfo Limit => hooks.Limit?.Invoke() ?? NoLimit;

    static readonly Assets.WeaponLimitInfo NoLimit = new();

    /// <summary>
    /// The most weapons the acting player can carry, 0 for no limit: their class's
    /// `player.weaponlimit`, else game-info's weapon-limit count
    /// </summary>
    internal int LimitCount => LimitOf(session.PlayerState.RoleClass ?? session.PlayerState.PlayerClass);

    /// <summary>The most weapons a player class can carry, 0 for no limit</summary>
    internal int LimitOf(string playerClass) =>
        inventory.GetIntProperty(playerClass, "player.weaponlimit", -1) is >= 0 and var own ? own : Math.Max(Limit.Count, 0);

    /// <summary>Whether the acting player can only carry so many weapons</summary>
    internal bool HasLimit => LimitCount > 0;

    /// <summary>
    /// Whether anyone in the game can only carry so many: what's everyone's (what an enemy drops)
    /// goes by this rather than by the player acting now
    /// </summary>
    internal bool AnyHasLimit =>
        Limit.Count > 0 || session.Players.Any(p => LimitOf(p.RoleClass ?? p.PlayerClass) > 0);

    void ShowMessage(string? text, string? style)
    {
        if (!string.IsNullOrEmpty(text))
            hooks.ShowMessage?.Invoke(text, style);
    }

    // Only weapons with ammo can be switched to. Out of ammo for the picked weapon, the player
    // keeps the fallback it forced (the knife) and the pick stands, so the weapon comes back
    // when ammo turns up -- unless they switch to another weapon that still has ammo. With a
    // weapon-switching fallback (Blake Stone's pistol), that fallback can be picked by its key
    // too, and a key's pick is told (selected-message, unavailable-message), as bstone's
    // CheckWeaponChange.
    internal void CheckWeaponChange()
    {
        // Not while reloading, manning a mounted gun or with something latched on, as the original
        // Midnight Assault's CheckWeaponChange, nor riding a vehicle with a weapon of its own
        if (WeaponInHand.IsReloading(session.PlayerState.WeaponSprite) || session.PlayerState.Mount != null
            || session.PlayerState.Latch != null || session.PlayerState.VehicleGun != null)
            return;

        var switching = Switching;
        var usable = OwnedWeapons().Where(CanFire).ToList();
        if (switching.Fallback == null && !CanFire(session.PlayerState.ChosenWeapon) && session.PlayerState.Weapon != null)
            usable.Remove(session.PlayerState.Weapon);
        if (usable.Count == 0)
            return;

        string? newWeapon = null;
        bool picked = false;
        var current = session.PlayerState.Weapon != null ? usable.IndexOf(session.PlayerState.Weapon) : -1;

        if (session.PlayerInput.IsFreshPress(ButtonType.NextWeapon))
        {
            newWeapon = usable[(current + 1) % usable.Count];
            picked = true;
        }
        else if (session.PlayerInput.IsFreshPress(ButtonType.PrevWeapon))
        {
            newWeapon = usable[current <= 0 ? usable.Count - 1 : current - 1];
            picked = true;
        }
        else
        {
            for (var slot = 0; slot < SlotButtons.Length; slot++)
            {
                if (!session.PlayerInput.IsFreshPress(SlotButtons[slot]))
                    continue;

                // The best weapon with ammo in that slot; pressed again with one of the slot's
                // weapons already in hand, the next one in the slot.
                var inSlot = usable.Where(w => WeaponSlot(w) == slot).ToList();
                if (inSlot.Count == 0)
                {
                    // A weapon's slot with none held that can fire is told so; any other slot's
                    // key uses an item held for it (Planet Strike's fission detonator, Gameplay/PlayerUse.cs)
                    if (!string.IsNullOrEmpty(switching.UnavailableMessage) && IsWeaponSlot(slot))
                        ShowMessage(switching.UnavailableMessage, switching.MessageStyle);
                    else
                        hooks.UseSlotItem(slot);
                    break;
                }
                var inHand = session.PlayerState.Weapon != null ? inSlot.IndexOf(session.PlayerState.Weapon) : -1;
                newWeapon = inHand >= 0
                    ? inSlot[(inHand + 1) % inSlot.Count]
                    : inSlot.OrderBy(WeaponSelectionOrder).First();
                picked = true;
                // The weapon in hand picked again stays; with a fallback, it's the pick now if it
                // was only fallen back to (bstone's key sets chosenweapon)
                if (newWeapon == session.PlayerState.Weapon
                    && (switching.Fallback == null || newWeapon == session.PlayerState.ChosenWeapon))
                    newWeapon = null;
                break;
            }
        }

        if (newWeapon != null)
        {
            session.PlayerState.Weapon = session.PlayerState.ChosenWeapon = newWeapon;
            DrawWeapon();
        }
        if (picked)
            ShowMessage(switching.SelectedMessage, switching.MessageStyle);
    }

    // Whether any weapon the game has goes in that slot (bstone's weapon keys: 1-5, 1-6 in Planet Strike)
    bool IsWeaponSlot(int slot) => AllWeapons().Any(w => WeaponSlot(w) == slot);

    /// <summary>
    /// The weapon taken up when the picked one can't fire: weapon-switching's fallback if it's held
    /// and can, else the best held weapon that can (null for none)
    /// </summary>
    internal string? FallbackWeapon() =>
        Switching.Fallback is { Length: > 0 } fallback && inventory.Has(fallback) && CanFire(fallback)
            ? fallback
            : BestWeapon(canFire: true);

    /// <summary>
    /// Takes up the fallback (FallbackWeapon) in place of the picked weapon, which can't fire, and
    /// says why: its ammo's gone (empty-message) or too little for a shot (low-message). Without
    /// weapon-switching take-back, the fallback becomes the pick.
    /// </summary>
    internal void FallBack(string fallback)
    {
        var switching = Switching;
        var picked = session.PlayerState.ChosenWeapon;
        session.PlayerState.Weapon = fallback;
        if (!switching.TakeBack)
            session.PlayerState.ChosenWeapon = fallback;
        DrawWeapon();

        if (picked == null || picked == fallback)
            return;
        var ammoType = WeaponAmmoType(picked);
        bool empty = ammoType == null || inventory.GetCount(ammoType) <= 0;
        ShowMessage(empty ? switching.EmptyMessage : switching.LowMessage,
            switching.FallbackMessageStyle ?? switching.MessageStyle);
    }

    // The slot key (1-9, 0) that picks a weapon; -1 for one with no `weapon.slot`, which only
    // next/previous weapon reach.
    internal int WeaponSlot(string weapon) => inventory.GetIntProperty(weapon, "weapon.slot", -1);

    // Slot order for cycling, as on the keyboard: 1-9, then 0, then weapons with no slot.
    int WeaponSlotOrder(string weapon) => WeaponSlot(weapon) switch { 0 => 10, < 0 => 11, var slot => slot };

    internal int WeaponSelectionOrder(string weapon) =>
        inventory.GetIntProperty(weapon, "weapon.selectionorder", int.MaxValue);

    /// <summary>The ammo a weapon shoots, or null for one that needs none (the knife).</summary>
    internal string? WeaponAmmoType(string? weapon)
    {
        if (weapon == null || inventory.GetIntProperty(weapon, "weapon.ammouse1", 0) <= 0)
            return null;
        var type = inventory.GetStringProperty(weapon, "weapon.ammotype1");
        return string.IsNullOrEmpty(type) || type.Equals("None", StringComparison.OrdinalIgnoreCase) ? null : type;
    }

    /// <summary>
    /// The item a weapon's loaded rounds are held as (`weapon.magazine`), or null for one that
    /// shoots straight from its ammo. The magazine's `inventory.maxamount` is the clip size; A_Reload
    /// fills it from the weapon's ammo (`weapon.ammotype1`), and shots come out of it.
    /// </summary>
    internal string? WeaponMagazine(string? weapon) =>
        WeaponAmmoType(weapon) != null && inventory.GetStringProperty(weapon!, "weapon.magazine") is { Length: > 0 } magazine
            ? magazine
            : null;

    int ShotCost(string weapon) => inventory.GetIntProperty(weapon, "weapon.ammouse1", 0);

    /// <summary>
    /// Whether the player has the ammo for one shot of <paramref name="weapon"/>: for one with a
    /// magazine, loaded or still to load (it can be taken up, and reloads before it shoots).
    /// </summary>
    internal bool CanFire(string? weapon)
    {
        if (weapon == null)
            return false;
        var ammoType = WeaponAmmoType(weapon);
        return ammoType == null
            || inventory.GetCount(ammoType) >= ShotCost(weapon)
            || (WeaponMagazine(weapon) is { } magazine && inventory.GetCount(magazine) >= ShotCost(weapon));
    }

    /// <summary>Whether a shot of <paramref name="weapon"/> is ready to go: loaded in its magazine, for one with a magazine</summary>
    internal bool IsLoaded(string? weapon) =>
        WeaponMagazine(weapon) is { } magazine ? inventory.GetCount(magazine) >= ShotCost(weapon!) : CanFire(weapon);

    /// <summary>Whether <paramref name="weapon"/>'s magazine has room and there's ammo to put in it</summary>
    internal bool CanReload(string? weapon) =>
        WeaponMagazine(weapon) is { } magazine && !inventory.IsFull(magazine) && inventory.GetCount(WeaponAmmoType(weapon)!) > 0;

    /// <summary>
    /// Moves up to <paramref name="rounds"/> (all that fit when null) from the weapon in hand's
    /// ammo into its magazine; returns how many went in.
    /// </summary>
    internal int Reload(int? rounds = null)
    {
        var weapon = session.PlayerState.Weapon;
        if (WeaponMagazine(weapon) is not { } magazine)
            return 0;
        var ammoType = WeaponAmmoType(weapon)!;
        int room = inventory.GetMaxAmount(magazine) - inventory.GetCount(magazine);
        int moved = inventory.Give(magazine, Math.Min(Math.Min(rounds ?? room, room), inventory.GetCount(ammoType)));
        inventory.Take(ammoType, moved);
        DrawAmmo();
        return moved;
    }

    /// <summary>Takes one shot's ammo for the weapon in hand, from its magazine if it has one (unless the ammo cheat is on).</summary>
    internal void UseAmmo()
    {
        var weapon = session.PlayerState.Weapon;
        var ammoType = WeaponAmmoType(weapon);
        if (ammoType != null && !(session.AmmoCheat != 0))
            inventory.Take(WeaponMagazine(weapon) ?? ammoType, ShotCost(weapon!));
        DrawAmmo();
    }

    /// <summary>The held weapons, in slot order and worst to best within a slot.</summary>
    internal List<string> OwnedWeapons() =>
        inventory.Items.Keys
            .Where(item => inventory.FindClass(item, "Weapon") != null
                && inventory.FindClass(item, "WeaponGiver") == null)
            .OrderBy(WeaponSlotOrder)
            .ThenByDescending(WeaponSelectionOrder)
            .ToList();

    /// <summary>The best held weapon (lowest selectionorder), optionally only among those with ammo.</summary>
    internal string? BestWeapon(bool canFire = false) =>
        OwnedWeapons()
            .Where(w => !canFire || CanFire(w))
            .OrderBy(WeaponSelectionOrder)
            .FirstOrDefault();

    // The status bar shows the ammo of the weapon the player picked, even while out of ammo
    // forces a fallback; with an ammo-less weapon picked, the ammo of the best one that has some.
    string? DisplayAmmoType() =>
        WeaponAmmoType(session.PlayerState.ChosenWeapon)
        ?? OwnedWeapons().OrderBy(WeaponSelectionOrder).Select(WeaponAmmoType).FirstOrDefault(t => t != null);

    internal int GetAmmo() => DisplayAmmoType() is { } type ? inventory.GetCount(type) : 0;

    internal void DrawAmmo()
    {
        if (statusBar.StatusBarHidden) return;
        // only-with-ammo: nothing while the weapon in hand needs none (Blake Stone's auto charge pistol)
        bool hide = statusBar.StatusBar.Get("ammo")?.OnlyWithAmmo == true && WeaponAmmoType(session.PlayerState.Weapon) == null;
        // item: what to count while the weapon picked uses none (Planet Strike's charge units)
        int ammo = WeaponAmmoType(session.PlayerState.ChosenWeapon) == null && statusBar.StatusBar.Get("ammo")?.Item is { Length: > 0 } item
            ? inventory.GetCount(item)
            : GetAmmo();
        statusBar.LatchNumber("ammo", ammo, hide);
        // clip: the rounds loaded in the weapon in hand's magazine; nothing for one without
        statusBar.LatchNumber("clip", WeaponMagazine(session.PlayerState.Weapon) is { } magazine ? inventory.GetCount(magazine) : 0,
            hide: WeaponMagazine(session.PlayerState.Weapon) == null);
        statusBar.DrawCounts();         // a carried item's count (medkits) changes with ammo's
        DrawAmmoGauge();
    }

    /// <summary>Gives <paramref name="amount"/> of every ammo type; returns how much was taken in all.</summary>
    internal int GiveAllAmmo(int amount) =>
        inventory.GetClassesDerivedFrom("Ammo")
            .Select(inventory.GetItemType)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Sum(type => GiveAmmo(type, amount));

/*
===============
=
= GiveAmmo
=
= Returns how much was actually taken (0 when the stack was already full)
=
===============
*/

    internal int GiveAmmo(string ammoType, int ammo)
    {
        // Out of ammo had forced a fallback (the knife): A_WeaponReady takes the picked weapon
        // back up once the fallback is idle again.
        var added = inventory.Give(ammoType, ammo);
        DrawAmmo();
        return added;
    }

    // The weapon in hand's picture, and what goes with it: its ammo (a new weapon can shoot
    // another ammo type, and a layout can draw the ammo over the picture) and its charge
    internal void DrawWeapon()
    {
        if (statusBar.StatusBarHidden) return;
        statusBar.DrawWeaponPic();
        statusBar.DrawOtherWeapons(CountedWeapons());
        statusBar.DrawWeaponName();
        DrawWeaponSlots();
        DrawAmmo();
        DrawCharge();
    }

    /// <summary>
    /// Every weapon in actordefs that can be held, as held item types: a Blue reskin counts as
    /// its base weapon, and base classes with no Ready state (WolfWeapon) and WeaponGivers are
    /// left out.
    /// </summary>
    internal List<string> AllWeapons() =>
        inventory.GetClassesDerivedFrom("Weapon")
            .Where(w => inventory.FindClass(w, "WeaponGiver") == null
                && inventory.CreateActor(w)?.ResolvedStates.ContainsKey(WeaponInHand.WeaponReadyState) == true)
            .Select(inventory.GetItemType)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Gives a weapon by class name with a pickup's worth (6) of its ammo.</summary>
    internal void GiveWeapon(string weapon) =>
        TryGiveWeapon(weapon, 6);

    /// <summary>Gives every weapon there is (AllWeapons), without ammo; only those <paramref name="canHold"/> allows when given.</summary>
    internal void GiveAllWeapons(Func<string, bool>? canHold = null)
    {
        foreach (var weapon in AllWeapons().Where(w => canHold?.Invoke(w) != false))
            TryGiveWeapon(weapon, 0);
    }

    /// <summary>
    /// The weapons a pickup hands out: a WeaponGiver's `weapongiver.weapon`, a list or one
    /// weapon, the first being the one it's for (the gatling upgrade's [GatlingGun, MachineGun]:
    /// vanilla's chaingun brought the machine gun along); else the pickup itself
    /// </summary>
    internal static List<string> GivenWeapons(string pickup, object? giverWeapons) => giverWeapons switch
    {
        string { Length: > 0 } one => [one],
        IEnumerable<object> list when list.Any() => list.Select(w => w.ToString() ?? "").ToList(),
        _ => [pickup],
    };

    internal static List<string> GivenWeapons(Entities.Actors.Actor pickup) =>
        GivenWeapons(pickup.Name, pickup.Properties.GetValueOrDefault("weapongiver.weapon"));

    /// <summary>The held weapons that take up the weapon-limit's places</summary>
    internal List<string> CountedWeapons() => OwnedWeapons().Where(CountsTowardLimit).ToList();

    // Whether a held weapon takes up one of the weapon-limit's places: not one that's
    // weapon.uncounted (the knife), nor what the player only has for a while (a gun they man or
    // ride with, a struggle's, a disguise's papers)
    bool CountsTowardLimit(string weapon) =>
        !IsSet(weapon, "weapon.uncounted") && !IsSet(weapon, "weapon.mounted") && !IsSet(weapon, "weapon.latch")
        && !IsSet(weapon, "weapon.papers") && !string.Equals(weapon, session.PlayerState.VehicleGun, StringComparison.OrdinalIgnoreCase);

    bool IsSet(string weapon, string property) =>
        inventory.GetProperty(weapon, property) is { } value && (value is true || bool.TryParse(value.ToString(), out var b) && b);

    /// <summary>
    /// Whether the weapon-limit keeps the acting player from taking a pickup's weapon: it's not one
    /// they have (its ammo they can always take), and as many as they can carry are held already
    /// </summary>
    internal bool NoRoomFor(Entities.Actors.Weapon pickup)
    {
        if (!HasLimit)
            return false;
        var weapon = GivenWeapons(pickup)[0];
        return !inventory.Has(weapon) && CountsTowardLimit(weapon) && CountedWeapons().Count >= LimitCount;
    }

    /// <summary>
    /// The held weapon a swap leaves behind (game-info weapon-limit): the one in hand, or with an
    /// uncounted one in hand (the knife) the one it's in place of, else the worst they have. Null
    /// when nothing can be swapped now: weapons can't be changed, or use isn't the way to.
    /// </summary>
    internal string? WeaponToSwap()
    {
        var playerstate = session.PlayerState;
        if (!HasLimit || string.Equals(Limit.Swap, "never", StringComparison.OrdinalIgnoreCase) || WeaponHeldFast)
            return null;

        var counted = CountedWeapons();
        return counted.Find(w => w == playerstate.Weapon) ?? counted.Find(w => w == playerstate.ChosenWeapon)
            ?? counted.OrderByDescending(WeaponSelectionOrder).FirstOrDefault();
    }

    // The weapon in hand can't be put down: a gun they man or ride with, a struggle, a power-up's
    bool WeaponHeldFast =>
        session.PlayerState.Mount != null || session.PlayerState.Latch != null || session.PlayerState.VehicleGun != null
        || Powerups.HoldsAWeapon(inventory);

    /// <summary>
    /// The weapon the drop weapon key puts down: the one in hand, if it takes up one of the
    /// weapon-limit's places, can lie on the floor and isn't the last they have; else null
    /// </summary>
    /// <param name="whateverTheLimit">Asked by a script: with no weapon-limit too, or one that has no drop key</param>
    internal string? WeaponToDrop(bool whateverTheLimit = false)
    {
        if (!whateverTheLimit && !(HasLimit && Limit.Drop) || WeaponHeldFast)
            return null;
        return session.PlayerState.Weapon is { } weapon && inventory.Has(weapon) && CountsTowardLimit(weapon) && CanBeDropped(weapon)
            && OwnedWeapons().Count > 1 ? weapon : null;
    }

    /// <summary>
    /// Takes up to so many of an item the acting player holds, and returns how many it was: a weapon
    /// with the rounds loaded in it, and if it was in hand, the best one left is taken up
    /// </summary>
    internal int TakeItem(string item, int amount)
    {
        var type = inventory.GetItemType(item);
        int held = inventory.GetCount(type);
        int taken;
        if (held > 0 && amount >= held && inventory.FindClass(type, "Weapon") != null)
        {
            GiveUpWeapon(type);
            taken = held;
        }
        else
            taken = inventory.Take(type, amount);

        if (session.PlayerState.ChosenWeapon is { } chosen && !inventory.Has(chosen)
            || session.PlayerState.Weapon is { } weapon && !inventory.Has(weapon))
            TakeUpBest();
        else
            DrawWeapon();
        statusBar.DrawKeys();
        return taken;
    }

    /// <summary>Takes up the best weapon left that can fire, else the best left, else none</summary>
    internal void TakeUpBest()
    {
        session.PlayerState.Weapon = session.PlayerState.ChosenWeapon = BestWeapon(canFire: true) ?? BestWeapon();
        DrawWeapon();
    }

    /// <summary>
    /// Takes a held weapon away with the rounds loaded in it, which it returns (0 for one with no
    /// magazine, or whose magazine another held weapon loads from too)
    /// </summary>
    internal int GiveUpWeapon(string weapon)
    {
        inventory.Take(weapon, inventory.GetCount(weapon));
        if (WeaponMagazine(weapon) is not { } magazine
            || OwnedWeapons().Any(w => string.Equals(WeaponMagazine(w), magazine, StringComparison.OrdinalIgnoreCase)))
            return 0;
        return inventory.Take(magazine, inventory.GetCount(magazine));
    }

    /// <summary>
    /// Whether a weapon can lie on the floor: it has a Spawn state (Wolf3D's pistol hasn't, as no
    /// level ever had one to pick up)
    /// </summary>
    internal bool CanBeDropped(string weapon) =>
        inventory.CreateActor(weapon)?.ResolvedStates.ContainsKey("Spawn") == true;

    /// <summary>A weapon just swapped for taken in hand, whatever the game's pickup-switch</summary>
    internal void TakeInHand(string weapon)
    {
        session.PlayerState.Weapon = session.PlayerState.ChosenWeapon = inventory.GetItemType(weapon);
        DrawWeapon();
    }

    /// <summary>
    /// Marks a weapon a player put down with the rounds left in it, which are all it gives whoever
    /// picks it up: not another weapon.ammogive1, or putting one down and taking it back would make
    /// ammo. Kept in Temp3 (one more than the rounds; 0 for any other pickup), which saves and
    /// joining games carry already.
    /// </summary>
    internal static void SetDroppedRounds(Entities.Actors.Actor weapon, int rounds) =>
        weapon.Temp3 = (short)Math.Min(rounds + 1, short.MaxValue);

    /// <summary>
    /// Marks a weapon as just dropped by a player, so it isn't picked straight back up: only once
    /// they've stepped away from it (Rendering/PlayerView.cs). Kept in Temp2: their number, and one more.
    /// </summary>
    internal static void SetDroppedBy(Entities.Actors.Actor weapon, Entities.PlayerState player) =>
        weapon.Temp2 = (short)(player.Number + 1);

    /// <summary>Whether a player dropped a weapon where they still are (<see cref="SetDroppedBy"/>)</summary>
    internal static bool WasDroppedBy(Entities.Actors.Actor weapon, Entities.PlayerState player) =>
        weapon.Temp3 > 0 && weapon.Temp2 == player.Number + 1;

    static int? DroppedRounds(Entities.Actors.Actor weapon) => weapon.Temp3 > 0 ? weapon.Temp3 - 1 : null;

    // The pickup's ammo goes with the weapon it's for; the rest of a giver's weapons come
    // without any (vanilla's chaingun gave 6 rounds in all), and only those the player's class
    // can hold (canHold). With a weapon-limit a giver only gives the weapon it's for, and a weapon
    // there's no room for gives nothing.
    internal bool TryGiveWeapon(Entities.Actors.Weapon pickup, Func<string, bool>? canHold = null)
    {
        if (NoRoomFor(pickup))
            return false;
        var ammoGive = DroppedRounds(pickup) ?? (pickup.Properties.TryGetValue("weapon.ammogive1", out var ammo)
            ? Convert.ToInt32(ammo)
            : 0);

        var given = GivenWeapons(pickup);
        bool took = TryGiveWeapon(given[0], ammoGive);
        foreach (var weapon in given.Skip(HasLimit ? given.Count : 1).Where(w => canHold?.Invoke(w) != false))
            took |= TryGiveWeapon(weapon, 0);
        return took;
    }

    // Weapon pickups always come with ammo (vanilla GiveWeapon gave 6) of the weapon's own
    // type, and a weapon that's better than anything held becomes the selected one (with
    // weapon-switching pickup-switch higher-slot, a new one in a higher slot than the one in
    // hand). Returns
    // false only when the player already owned the weapon and had no room for its ammo. A
    // weapon with a magazine comes loaded: an empty magazine takes what it gives first (the
    // original Midnight Assault's GiveWeapon), the rest going to its ammo.
    internal bool TryGiveWeapon(string weaponName, int ammoGive)
    {
        var oldBest = BestWeapon();
        bool had = inventory.Has(weaponName);

        var ammoType = WeaponAmmoType(weaponName);
        int loaded = ammoGive > 0 && WeaponMagazine(weaponName) is { } magazine && !inventory.Has(magazine)
            ? inventory.Give(magazine, ammoGive)
            : 0;
        int rest = ammoGive - loaded;
        var gotAmmo = loaded > 0 | (rest > 0 && ammoType != null && GiveAmmo(ammoType, rest) > 0);
        var gotWeapon = inventory.Give(weaponName, 1) > 0;

        // (not while a power-up holds a weapon in hand: End of Destiny's Knife Fury)
        if (!Powerups.HoldsAWeapon(inventory))
        {
            if (string.Equals(Switching.PickupSwitch, "higher-slot", StringComparison.OrdinalIgnoreCase))
            {
                // bstone's GiveWeapon: a weapon not held before, in a higher slot than the one in hand
                var inHand = session.PlayerState.Weapon;
                if (gotWeapon && !had && (inHand == null || WeaponSlot(weaponName) > WeaponSlot(inHand)))
                    session.PlayerState.Weapon = session.PlayerState.ChosenWeapon = weaponName;
            }
            else if (BestWeapon() is { } newBest && newBest != oldBest)
                session.PlayerState.Weapon = session.PlayerState.ChosenWeapon = newBest;
        }

        DrawWeapon();
        return gotWeapon || gotAmmo;
    }

    /// <summary>
    /// How the weapon in hand bobs: weapon.bobstyle (null when it has none, or names no style,
    /// which is warned of once), and weapon.bobrangex, bobrangey and bobspeed, 1 when left out
    /// </summary>
    internal WeaponBobShape BobShape(string? weapon)
    {
        if (weapon == null)
            return WeaponBobShape.Default;

        var name = inventory.GetStringProperty(weapon, "weapon.bobstyle");
        var style = WeaponBobShape.ParseStyle(name);
        if (style == null && name != null && warnedBobStyles.Add(weapon))
            WarningLog.Write($"Actor {weapon}: weapon.bobstyle {name} isn't a bob style (spring, normal, inverse, alpha, inversealpha, smooth, inversesmooth or none)");

        return new(style, BobNumber(weapon, "weapon.bobrangex"), BobNumber(weapon, "weapon.bobrangey"), BobNumber(weapon, "weapon.bobspeed"));
    }

    private readonly HashSet<string> warnedBobStyles = new(StringComparer.OrdinalIgnoreCase);

    private double BobNumber(string weapon, string key) =>
        double.TryParse(inventory.GetStringProperty(weapon, key), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : 1;

    // The charge (PlayerState.WeaponCharge): tics until the acting player's weapon is charged again; 0 when it's ready
    // (weapon.chargetics)

    /// <summary>The weapon in hand's `weapon.chargetics`: tics to charge between shots, 0 for none</summary>
    internal int WeaponChargeTics(string? weapon) =>
        weapon == null ? 0 : inventory.GetIntProperty(weapon, "weapon.chargetics", 0);

    /// <summary>Whether the weapon in hand charges between shots and isn't charged yet (its WAIT light)</summary>
    internal bool IsCharging() =>
        session.PlayerState.WeaponCharge > 0 && WeaponChargeTics(session.PlayerState.Weapon) > 0;

    /// <summary>
    /// Whether the weapon in hand can shoot now as far as its charge goes; if it can and it
    /// charges, starts the next charge (the shot empties it)
    /// </summary>
    internal bool TakeCharge()
    {
        int charge = WeaponChargeTics(session.PlayerState.Weapon);
        if (charge <= 0)
            return true;
        if (session.PlayerState.WeaponCharge > 0)
            return false;
        session.PlayerState.WeaponCharge = charge;
        DrawCharge();
        return true;
    }

    /// <summary>Counts the weapon's charge down, redrawing the status bar's charge light once it's ready</summary>
    internal void TickWeaponCharge()
    {
        if (session.PlayerState.WeaponCharge <= 0)
            return;
        session.PlayerState.WeaponCharge = Math.Max(session.PlayerState.WeaponCharge - (int)session.Tics, 0);
        if (session.PlayerState.WeaponCharge == 0)
            DrawCharge();
    }

    /// <summary>
    /// The charge light (statusbar.yaml charge): for a weapon that charges (weapon.chargetics),
    /// its ready picture once charged, else its wait picture
    /// </summary>
    internal void DrawCharge()
    {
        if (statusBar.StatusBarHidden) return;
        if (statusBar.StatusBar.Get("charge") is not { } element || WeaponChargeTics(session.PlayerState.Weapon) <= 0)
            return;
        var pic = session.PlayerState.WeaponCharge > 0 ? element.Wait : element.Ready;
        using var _ = statusBar.StatusBarOrigin(element);
        if (!string.IsNullOrEmpty(pic))
            graphics.DrawPic(pic, element.X, statusBar.StatusBarTop(element) + element.Y);
    }

    /// <summary>
    /// The weapon slot row (statusbar.yaml weapon-slots, Midnight Assault's): the slot numbers 1
    /// up to its slots, each followed by a space, in its colors: current for the weapon in hand's
    /// slot, held for a slot with a weapon held, else empty
    /// </summary>
    internal void DrawWeaponSlots()
    {
        if (statusBar.StatusBarHidden) return;
        if (statusBar.StatusBar.Get("weapon-slots") is not { } element)
            return;
        var font = element.Font ?? statusBar.StatusBar.Get("numbers")?.Font;
        if (string.IsNullOrEmpty(font))
            return;

        statusBar.ClearBox(element);
        var held = OwnedWeapons().Select(WeaponSlot).ToHashSet();
        int current = session.PlayerState.Weapon is { } weapon ? WeaponSlot(weapon) : -1;
        var x = element.X;
        for (int slot = 1; slot <= element.Slots; slot++)
        {
            string color = slot == current ? element.Colors.GetValueOrDefault("current", "White")
                : held.Contains(slot) ? element.Colors.GetValueOrDefault("held", "Grey")
                : element.Colors.GetValueOrDefault("empty", "DarkGrey");
            string text = $"{slot} ";
            using (statusBar.StatusBarOrigin(element))
                graphics.DrawText(x, statusBar.StatusBarTop(element) + element.Y, text, new Fonts.TextStyle(font, color));
            x += statusBar.TextWidth(text, font);
        }
    }

    /// <summary>
    /// The ammo gauge (statusbar.yaml ammo-gauge): a strip of segments, lit from the bottom for
    /// how full the weapon in hand's ammo is (any ammo at all lights one), colored by its levels
    /// for how many are unlit. Not drawn for a weapon that uses no ammo.
    /// </summary>
    internal void DrawAmmoGauge()
    {
        if (statusBar.StatusBarHidden) return;
        if (statusBar.StatusBar.Get("ammo-gauge") is not { } gauge || WeaponAmmoType(session.PlayerState.Weapon) is not { } ammoType)
            return;
        statusBar.DrawGauge(gauge, ammoType);
    }
}
