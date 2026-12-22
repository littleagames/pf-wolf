namespace PFWolf.Assets;

/// <summary>A secret cheat code in play (game-info cheats)</summary>
public record CheatCodeInfo
{
    /// <summary>Its keys, by key name ("M", "L", "I")</summary>
    public List<string> Keys { get; init; } = [];

    /// <summary>Typed one after another, then Enter (bstone's jam_buff), not held down together</summary>
    public bool Typed { get; init; }

    /// <summary>Health back to the class's most</summary>
    public bool Heal { get; init; }

    /// <summary>One of every key there is</summary>
    public bool AllKeys { get; init; }

    /// <summary>Every weapon the player's class can hold, the best taken in hand</summary>
    public bool AllWeapons { get; init; }

    /// <summary>This much of every kind of ammo (to each kind's most); 0 for none</summary>
    public int Ammo { get; init; }

    /// <summary>The score back to 0 (the next extra life's score left as it was, as Wolf3D's)</summary>
    public bool ResetScore { get; init; }

    /// <summary>With reset-score, not while the debug keys are open (bstone's DebugOk)</summary>
    public bool KeepScoreInDebug { get; init; }

    /// <summary>Tics added to the level's time (the original's 42000: the par time's bonus gone)</summary>
    public int Time { get; init; }

    /// <summary>A short message among the in-game ones (Blake Stone's info area "YOU CHEATER!")</summary>
    public string? InfoMessage { get; init; }

    /// <summary>A message box waiting for a key; each line may be a $language key</summary>
    public string? Message { get; init; }

    /// <summary>The sounds playing stop first, as Wolf3D's did</summary>
    public bool StopSounds { get; init; } = true;
}

/// <summary>
/// Game-info `weapon-switching:`. Unset, it's Wolf3D's way: out of ammo for the picked weapon, the
/// best one that can still fire is taken up (the knife) and the picked one comes back once there's
/// ammo; a pickup better than anything held is taken in hand; nothing is said. Blake Stone's (bstone's
/// CheckWeaponChange, T_Attack, GiveAmmo and GiveWeapon) falls back to the auto charge pistol with a
/// warning, and says whether a weapon key's weapon can be used.
/// </summary>
public record WeaponSwitchingInfo
{
    /// <summary>
    /// The weapon taken up when the picked one can't fire (Blake Stone's AutoChargePistol), if it's
    /// held and can; else, or when unset, the best held weapon that can. Set, it can be picked by its
    /// key while it's in hand that way.
    /// </summary>
    public string? Fallback { get; init; }

    /// <summary>
    /// Whether the picked weapon is taken up again once it can fire (default true: Wolf3D, Planet
    /// Strike). False: the weapon fallen back to becomes the picked one, until the player picks
    /// another (Aliens of Gold's GiveAmmo leaves the pistol in hand).
    /// </summary>
    public bool TakeBack { get; init; } = true;

    /// <summary>
    /// Which new weapon a pickup puts in hand: "best" (default: one better than any held, by
    /// weapon.selectionorder) or "higher-slot" (one the player didn't have, in a higher weapon.slot
    /// than the weapon in hand: bstone's GiveWeapon)
    /// </summary>
    public string PickupSwitch { get; init; } = "best";

    /// <summary>Shown when a weapon key (or next/previous weapon) picks a weapon that can fire ("SELECTED WEAPON ACTIVATED AND READY.")</summary>
    public string? SelectedMessage { get; init; }

    /// <summary>
    /// Shown when a weapon key's slot has no weapon held that can fire, where the game has a weapon
    /// in that slot ("SELECTED WEAPON NOT CURRENTLY AVAILABLE.")
    /// </summary>
    public string? UnavailableMessage { get; init; }

    /// <summary>The style for the selected and unavailable messages; unset, the locked doors' (hud-messages lock-style)</summary>
    public string? MessageStyle { get; init; }

    /// <summary>Shown when the picked weapon's ammo has run out and the fallback is taken up ("ENERGY PACK DEPLETED")</summary>
    public string? EmptyMessage { get; init; }

    /// <summary>Shown when there's some of the picked weapon's ammo, too little for a shot, and the fallback is taken up ("NOT ENOUGH ENERGY FOR SELECTED WEAPON")</summary>
    public string? LowMessage { get; init; }

    /// <summary>The style for the empty and low messages; unset, message-style's</summary>
    public string? FallbackMessageStyle { get; init; }
}

/// <summary>
/// Game-info `weapon-limit:`. Unset, a player carries every weapon they find. With a count they carry
/// that many, not counting those that are `weapon.uncounted` (the knife), papers or guns they only
/// man, ride or struggle with; one more stays on the floor until they swap for it.
/// </summary>
public record WeaponLimitInfo
{
    /// <summary>The most weapons a player can carry; 0 (default) for no limit. A class's player.weaponlimit comes before it</summary>
    public int Count { get; init; }

    /// <summary>
    /// With no room left, what a weapon on the floor does: "use" (default: the use key swaps the one
    /// in hand for it) or "never" (it stays there)
    /// </summary>
    public string Swap { get; init; } = "use";

    /// <summary>
    /// Shown while standing at a weapon use would swap for: a $language key or the text, with %o for
    /// the weapon that would be dropped and %n for the one taken; empty for none
    /// </summary>
    public string SwapMessage { get; init; } = "$SWAPWEAPON";

    /// <summary>Shown while standing at a weapon there's no room for, with swap: never (%n the weapon); empty for none</summary>
    public string FullMessage { get; init; } = "$WEAPONSFULL";

    /// <summary>The style for both messages; unset, the locked doors' (hud-messages lock-style)</summary>
    public string? MessageStyle { get; init; }

    /// <summary>Whether the drop weapon key puts the weapon in hand down (default true)</summary>
    public bool Drop { get; init; } = true;
}

/// <summary>
/// Game-info `loadout:`. The weapons a player picks from as a new game starts (after the class,
/// before the skill) and in the multiplayer lobby. They come back with those after each death, in
/// place of the weapons player.startitem gives (not the uncounted ones: the knife stays). No
/// picking when unset, nor in demos.
/// </summary>
public record LoadoutInfo
{
    /// <summary>How many to pick; 0 (default) for as many as the weapon-limit lets them carry (1 with no limit)</summary>
    public int Count { get; init; }

    /// <summary>
    /// The weapons to pick from, keyed by weapon class, in menu order. A class is only offered those
    /// its player.weapons lets it carry. The first ones are picked to begin with.
    /// </summary>
    public Dictionary<string, LoadoutWeaponInfo?> Weapons { get; init; } = [];
}

/// <summary>A weapon in game-info's loadout: how it's shown, and what comes with it</summary>
public record LoadoutWeaponInfo
{
    /// <summary>The weapon's text on the menu, or a $language key; left out, its tag, else its class name</summary>
    public string? Name { get; init; }

    /// <summary>
    /// The picture shown beside the menu while it's highlighted, at the menu's selection-pic when it
    /// has one; left out, its inventory.icon
    /// </summary>
    public string? PicName { get; init; }

    /// <summary>What comes with it, as item: amount (its ammo, and the rounds in its magazine)</summary>
    public Dictionary<string, int> Items { get; init; } = [];
}

/// <summary>The style each kind of message over the view is shown in (whether they're on is setting-defaults messages)</summary>
public record HudMessagesInfo
{
    /// <summary>The style for an item's pickup message</summary>
    public string PickupStyle { get; init; } = "Default";

    /// <summary>The style for a locked door's message</summary>
    public string LockStyle { get; init; } = "Center";

    /// <summary>The style for what killed the player</summary>
    public string ObituaryStyle { get; init; } = "Obituary";
}

/// <summary>
/// A level objective (game-info `objectives:`). Its messages are text or $language keys, each %d
/// filled in turn: <see cref="Start"/> the total, <see cref="Progress"/> and <see cref="Stats"/>
/// done and total, <see cref="Refused"/> those left. None shows nothing.
/// </summary>
public record ObjectiveInfo
{
    /// <summary>Whether the level's exits (A_Exit, A_SecretExit) are shut until it's all done</summary>
    public bool BlocksExit { get; init; }

    /// <summary>Shown as a level with any to do starts (not a saved game loaded)</summary>
    public string? Start { get; init; }

    /// <summary>The fewest there must be for <see cref="Start"/> to be shown (the original's goal enemies: 2)</summary>
    public int StartFrom { get; init; } = 1;

    /// <summary>Shown as one more is done</summary>
    public string? Progress { get; init; }

    /// <summary>Shown as the last is done, after <see cref="Progress"/></summary>
    public string? Done { get; init; }

    /// <summary>Shown when an exit's refused while some are left</summary>
    public string? Refused { get; init; }

    /// <summary>A line in the automap's stats, while the level has any</summary>
    public string? Stats { get; init; }

    /// <summary>
    /// Each one still to do is marked over the view and on the automap (objective markers): a
    /// switch not yet thrown, a destructible wall not yet broken, an actor with the objective
    /// still alive. What a script counts itself (A_AddObjective) it marks itself (game.marker).
    /// </summary>
    public bool Marker { get; init; }

    /// <summary>The markers' label (text or a $language key); none, just the marker</summary>
    public string? MarkerLabel { get; init; }

    /// <summary>The markers' color (a color name, #RRGGBB or palette index); none, objective-markers' neutral</summary>
    public string? MarkerColor { get; init; }
}

/// <summary>Game-info `stealth:` (Gameplay/Stealth.cs). Messages are text or $language keys; none shows nothing.</summary>
public record StealthInfo
{
    /// <summary>An enemy has started to suspect the disguised player</summary>
    public string? Suspected { get; init; }

    /// <summary>Noticed in disguise: the disguise is lost</summary>
    public string? Blown { get; init; }

    /// <summary>Noticed out of disguise after killing unseen</summary>
    public string? Lost { get; init; }

    /// <summary>Noticed on a stealth-only map: the mission's failed</summary>
    public string? Caught { get; init; }

    /// <summary>A disguise refused (A_Disguise) while enemies are after the player</summary>
    public string? Alert { get; init; }

    /// <summary>Tics a suspicious enemy gives the player to show papers (the original's 10 seconds)</summary>
    public int SuspicionTics { get; init; } = 700;

    /// <summary>Tiles away (either way) past which a disguised player is ignored</summary>
    public int Range { get; init; } = 10;

    /// <summary>
    /// A level finished unseen without killing anyone, of some there, counts every kill: its kill
    /// ratio shows 100% at the end of the tally and its record has them all (Midnight Assault's
    /// "Infiltration successful!")
    /// </summary>
    public bool UnseenNoKillsCountsAll { get; init; }
}

/// <summary>
/// Game-info `kill-chain:` (Gameplay/KillChains.cs). Messages are text or $language keys. Each
/// prize is an item class dropped where the kill was, "Item if Weapon" only while the player
/// holds that weapon (nothing otherwise), or "heal N" to heal the player N points.
/// </summary>
public record KillChainInfo
{
    /// <summary>Tics after a kill within which the next one carries the chain on (Midnight Assault's 50); 0 for no chains</summary>
    public int Tics { get; init; }

    /// <summary>Shown from a chain of two kills on, one each; the last for any longer chain</summary>
    public List<string> Messages { get; init; } = [];

    /// <summary>From a chain of two kills on, one each, the last for any longer: a prize picked at random from it</summary>
    public List<List<string>> Prizes { get; init; } = [];

    /// <summary>A kill made unseen (Gameplay/Stealth.cs) gives the prize of a chain of 1 (none) up to this many, at random; 0 for none</summary>
    public int StealthPrize { get; init; }
}

/// <summary>
/// Game-info `level-bonuses:` (Gameplay/LevelBonuses.cs): the bonuses a level gives once each,
/// as the player gets all of something there
/// </summary>
public record LevelBonusesInfo
{
    /// <summary>Played as each bonus is shown (Blake Stone's ROLL_SCORESND); a bonus's own sound wins</summary>
    public string? Sound { get; init; }

    /// <summary>The hud-messages.yaml style the messages are shown in; a bonus's own style wins</summary>
    public string? Style { get; init; }

    /// <summary>The bonuses, checked in this order</summary>
    public List<LevelBonusInfo> Bonuses { get; init; } = [];
}

/// <summary>One of game-info level-bonuses' bonuses</summary>
public record LevelBonusInfo
{
    /// <summary>
    /// What gives it: all of something on the level -- kills, points (Blake Stone's points
    /// ratio), treasure, secrets, or informants (all of Blake Stone's informants still alive);
    /// `score`, the player's score reaching `at`; `extra-life`, an extra life for score
    /// (game-info extra-life-score); or `killed`, one of `actors` killed
    /// </summary>
    public string When { get; init; } = "";

    /// <summary>Only on a level that has at least one (Blake Stone's informants); else a level with none counts as all got</summary>
    public bool NeedsSome { get; init; }

    /// <summary>Only once these bonuses (by their `when`) have been given on the level</summary>
    public List<string> After { get; init; } = [];

    /// <summary>For `when: score`: the score that, reached, gives it</summary>
    public int At { get; init; }

    /// <summary>For `when: killed`: the actor classes whose death gives it</summary>
    public List<string> Actors { get; init; } = [];

    /// <summary>Given again each time (an extra life, the score rolling over); else once a level</summary>
    public bool Recurs { get; init; }

    /// <summary>The points it gives</summary>
    public int Points { get; init; }

    /// <summary>Health it gives, up to the player's max</summary>
    public int Health { get; init; }

    /// <summary>Items it gives, each with how many (as player.startitem): ammo up to its max</summary>
    public Dictionary<string, int> Give { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Shown when it's given: text or a $language key</summary>
    public string? Message { get; init; }

    /// <summary>Its message in a cluster (a Blake Stone mission) by number, in place of message</summary>
    public Dictionary<int, string> ClusterMessages { get; init; } = [];

    /// <summary>
    /// Shown in the status bar's score box in place of the score, for score-text-tics after its
    /// message comes up (Blake Stone's "-ROLL-" as the score rolls over)
    /// </summary>
    public string? ScoreText { get; init; }

    /// <summary>How long score-text is shown, in tics</summary>
    public int ScoreTextTics { get; init; }

    /// <summary>Its own message style, in place of level-bonuses' style</summary>
    public string? Style { get; init; }

    /// <summary>Its own sound, in place of level-bonuses' sound</summary>
    public string? Sound { get; init; }
}

/// <summary>
/// A palette-cycles run: colors first to last move along one place every so many tics, the last
/// coming round to first
/// </summary>
public record PaletteCycleInfo
{
    /// <summary>The run's first palette index</summary>
    public int First { get; init; }

    /// <summary>The run's last palette index</summary>
    public int Last { get; init; }

    /// <summary>Tics between moves</summary>
    public int Tics { get; init; } = 10;

    /// <summary>Every palette index these runs move (within 0-255)</summary>
    public static HashSet<int> IndicesOf(IEnumerable<PaletteCycleInfo>? cycles)
    {
        var indices = new HashSet<int>();
        foreach (var cycle in cycles ?? [])
            for (int i = Math.Max(cycle.First, 0); i <= Math.Min(cycle.Last, 255); i++)
                indices.Add(i);
        return indices;
    }
}

/// <summary>One of the automap's stats lines (game-info automap-stats-lines)</summary>
public record AutomapStatsLine
{
    /// <summary>
    /// Text or a $language key, filled from <see cref="Values"/>: {0}, {1}... by place, or each %d
    /// (and %s) in turn, from each value's done and total, or its text (time, level)
    /// </summary>
    public string Text { get; init; } = "";

    /// <summary>
    /// The stats it's filled from: kill, secret, treasure, objective.NAME (each with level.,
    /// episode., game. or ever. in front for a wider scope), time, level, item.NAME
    /// </summary>
    public List<string> Values { get; init; } = [];

    /// <summary>A theme color name, #RRGGBB or palette index; the theme's AutomapStats when unset</summary>
    public string? Color { get; init; }

    /// <summary>A stat the line shows only with some of: its total at least 1 (or <see cref="MinTotal"/>)</summary>
    public string? OnlyWith { get; init; }

    /// <summary>
    /// The least total <see cref="OnlyWith"/>'s stat (or else the first value) must have for the line
    /// to show: Midnight Assault's target enemies, only with two or more
    /// </summary>
    public int MinTotal { get; init; }

    /// <summary>Episodes (game-info episodes' ids) the line shows in, by the level's; every one when empty</summary>
    public List<string> Episodes { get; init; } = [];

    /// <summary>In place of a line: each level objective's own stats line (game-info objectives' stats), while the level has any</summary>
    public bool Objectives { get; init; }
}

/// <summary>
/// The automap key's popup (game-info stats-popup): pic at x, y, then the overhead map and the
/// stat bars over it, laid out as the elevator's (gamepacks/{pack}/elevator.yaml overhead, stats)
/// </summary>
public record StatsPopupInfo
{
    /// <summary>The picture drawn first</summary>
    public string? Pic { get; init; }

    /// <summary>The picture's left edge, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>The picture's top edge</summary>
    public int Y { get; init; }

    /// <summary>
    /// The level's whole map, north up; with Shift held, the 64 tiles about the player turned so
    /// the way they face is up. None: no map (Planet Strike's).
    /// </summary>
    public ElevatorOverhead? Overhead { get; init; }

    /// <summary>The floor's stat bars, drawn at once</summary>
    public ElevatorStats? Stats { get; init; }
}
