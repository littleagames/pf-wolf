using PFWolf.Assets;
using PFWolf.Managers;

namespace PFWolf.Gameplay;

/// <summary>
/// The weapons a player picks to start with (game-info `loadout:`): which their class can pick
/// from and how many, whether picks are any good, and giving them. The picks are kept in
/// PlayerState.Loadout, so they're what the player comes back with after dying.
/// </summary>
internal sealed class Loadouts(
    Func<LoadoutInfo> loadout,
    InventoryManager inventory,
    PlayerClassRules classes,
    PlayerWeapons weapons)
{
    // The loadout's weapons that aren't any, each told once
    readonly HashSet<string> warned = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The weapons a player class can pick from, as held item types, in game-info's order</summary>
    internal List<string> Choices(string playerClass)
    {
        var choices = new List<string>();
        foreach (var name in loadout().Weapons.Keys)
        {
            if (inventory.FindClass(name, "Weapon") is not { } weapon || inventory.FindClass(name, "WeaponGiver") != null)
            {
                if (warned.Add(name))
                    WarningLog.Write($"game-info loadout: '{name}' isn't a weapon that can be held (an actordefs class descended from Weapon)");
                continue;
            }
            var type = inventory.GetItemType(weapon);
            if (classes.PlayerClassCanPickUp(weapon, playerClass) && !choices.Contains(type, StringComparer.OrdinalIgnoreCase))
                choices.Add(type);
        }
        return choices;
    }

    /// <summary>
    /// How many a player class picks: the loadout's count, else as many as it can carry; never
    /// more than it can carry, or than there are to pick from (0 when there's nothing to)
    /// </summary>
    internal int Needed(string playerClass)
    {
        int limit = weapons.LimitOf(playerClass);
        int count = loadout().Count > 0 ? loadout().Count : limit > 0 ? limit : 1;
        if (limit > 0)
            count = Math.Min(count, limit);
        return Math.Min(count, Choices(playerClass).Count);
    }

    /// <summary>What's picked to begin with: the first ones; null when there's nothing to pick</summary>
    internal IReadOnlyList<string>? Default(string playerClass) =>
        Needed(playerClass) is > 0 and var needed ? Choices(playerClass).Take(needed).ToList() : null;

    /// <summary>
    /// The picks in game-info's order, if a player class can start with them: as many as it picks,
    /// each one it can, none twice; else null
    /// </summary>
    internal IReadOnlyList<string>? Check(string playerClass, IEnumerable<string>? picks)
    {
        if (picks == null || Needed(playerClass) is not (> 0 and var needed))
            return null;
        var wanted = picks.ToList();
        var picked = Choices(playerClass).Where(choice => wanted.Contains(choice, StringComparer.OrdinalIgnoreCase)).ToList();
        return picked.Count == needed && wanted.Count == needed ? picked : null;
    }

    /// <summary>
    /// What a player in a network game starts with, from what their machine sent ("A,B"): their
    /// picks, or the ones picked to begin with if they're no good. Every machine works it out alike.
    /// </summary>
    internal IReadOnlyList<string>? FromText(string playerClass, string? text) =>
        Check(playerClass, Split(text)) ?? Default(playerClass);

    internal static string[] Split(string? text) =>
        (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    internal static string Join(IReadOnlyList<string>? picks) => string.Join(",", picks ?? []);

    /// <summary>Every set of weapons a player class can start with, the one picked to begin with first (the lobby steps through them)</summary>
    internal List<IReadOnlyList<string>> Combinations(string playerClass)
    {
        var choices = Choices(playerClass);
        int needed = Needed(playerClass);
        var all = new List<IReadOnlyList<string>>();
        void Pick(int from, List<string> picked)
        {
            if (picked.Count == needed)
            {
                all.Add(picked);
                return;
            }
            for (int i = from; i <= choices.Count - (needed - picked.Count); i++)
                Pick(i + 1, [.. picked, choices[i]]);
        }
        if (needed > 0)
            Pick(0, []);
        return all;
    }

    /// <summary>How game-info shows a weapon of the loadout, and what comes with it</summary>
    internal LoadoutWeaponInfo InfoOf(string weapon) =>
        loadout().Weapons.FirstOrDefault(entry => string.Equals(inventory.GetItemType(entry.Key), weapon, StringComparison.OrdinalIgnoreCase)).Value
            ?? new LoadoutWeaponInfo();

    /// <summary>A weapon's name for a menu (text or a $language key): the loadout's, else its tag, else its class with its words apart</summary>
    internal string NameOf(string weapon) =>
        InfoOf(weapon).Name is { Length: > 0 } name ? name
            : inventory.GetStringProperty(weapon, "tag") is { Length: > 0 } tag ? tag
            : System.Text.RegularExpressions.Regex.Replace(weapon, "(?<=[a-z])(?=[A-Z])", " ");

    /// <summary>A weapon's picture for the menu: the loadout's, else its inventory.icon</summary>
    internal string? PictureOf(string weapon) =>
        InfoOf(weapon).PicName is { Length: > 0 } pic ? pic : inventory.GetStringProperty(weapon, "inventory.icon");

    /// <summary>
    /// Gives the acting player their picks in place of the weapons they start with that take up a
    /// weapon-limit's places (the knife stays), with what comes with each. The rest of
    /// player.startitem (ammo, armor) is theirs already.
    /// </summary>
    internal void Give(IReadOnlyList<string> picks)
    {
        foreach (var weapon in weapons.CountedWeapons())
            weapons.GiveUpWeapon(weapon);
        foreach (var weapon in picks)
        {
            inventory.Give(weapon, 1);
            foreach (var (item, amount) in InfoOf(weapon).Items)
                inventory.Give(item, amount);
        }
    }
}
