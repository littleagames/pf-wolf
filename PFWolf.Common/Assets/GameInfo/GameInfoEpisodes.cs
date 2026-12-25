namespace PFWolf.Assets;

/// <summary>
/// A skill in game-info's skills, which are listed easiest first. A skill's place in that list
/// (0 for the first) is what saves record and what mapdefs min-skill compares against.
/// </summary>
public record SkillInfo
{
    /// <summary>The skill's text on the New Game menu, or a $language key</summary>
    public string Name { get; init; } = null!;

    /// <summary>
    /// The picture shown beside the skills while this one is highlighted (Wolf3D's faces), at the
    /// menu's selection-pic when it has one
    /// </summary>
    public string PicName { get; init; } = null!;

    /// <summary>How much of the damage the player is dealt they take (default 1; the easiest skill's 0.25)</summary>
    public float DamageTaken { get; init; } = 1;

    /// <summary>
    /// How much of a blast (A_Explode "hurtplayer") the player takes on this skill, before
    /// damage-taken (default 1). Blake Stone's Novice has 0: blasts don't hurt Blake, except one
    /// that's an attack (A_Explode "attack", the floating bomb's), which ignores this.
    /// </summary>
    public float BlastDamageTaken { get; init; } = 1;

    /// <summary>
    /// The actordefs property enemies take their health from on this skill (e.g. health.normal);
    /// an enemy without it, or a skill without one, uses the enemy's plain `health`
    /// </summary>
    public string? EnemyHealth { get; init; }

    /// <summary>
    /// The points between extra lives on this skill, in place of the game's extra-life-score; 0 for
    /// never, and the game's when left out
    /// </summary>
    public int? ExtraLifeScore { get; init; }
}

/// <summary>A class in game-info's player-classes: how the class menu shows it</summary>
public record PlayerClassInfo
{
    /// <summary>
    /// The class's text on the class menu, or a $language key; left out, the class's tag
    /// property (the name obituaries use), else its class name
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// The picture shown beside the class menu while this class is highlighted, at the menu's
    /// selection-pic when it has one; none when left out
    /// </summary>
    public string? PicName { get; init; }
}

public record EpisodeInfo
{
    /// <summary>
    /// Text displayed to title the episode
    /// </summary>
    public string Name { get; init; } = null!;

    /// <summary>
    /// Map asset value of which map to start the episode (none for a locked one)
    /// </summary>
    public string StartMap { get; init; } = null!;

    /// <summary>
    /// "locked-message": the episode is listed but can't be played (the shareware's episodes 2-6);
    /// picking it shows this text (or $LANGUAGE key) instead
    /// </summary>
    public string? LockedMessage { get; init; }

    public bool Locked => !string.IsNullOrWhiteSpace(LockedMessage);

    /// <summary>
    /// "starts-locked": the episode is greyed out, and can't be picked, until the player unlocks
    /// it (its key, by A_Unlock, Lua game.unlock or the unlock command), from then on in every
    /// game (progress.cfg: Gameplay/Unlocks.cs)
    /// </summary>
    public bool StartsLocked { get; init; }

    /// <summary>"locked-name": shown in place of the name while it's locked (text or $LANGUAGE key)</summary>
    public string? LockedName { get; init; }

    /// <summary>
    /// "level-select": the maps the player can start the episode from, picked on a "Choose
    /// Level" menu after this one (menudefs new-level) in this order; none starts at start-map.
    /// A map that starts-locked is greyed out (as its locked-name) until its name is unlocked.
    /// </summary>
    public List<string> LevelSelect { get; init; } = [];

    /// <summary>
    /// "level-select-after": the level menu only shows once this name is unlocked (Midnight
    /// Assault's campaign, once it's been finished); until then the episode starts at start-map
    /// </summary>
    public string? LevelSelectAfter { get; init; }

    /// <summary>
    /// Graphic asset that is used to display on the episode menu
    /// </summary>
    public string PicName { get; init; } = null!;

    /// <summary>
    /// Single key press to auto jump to the episode in the menu list
    /// </summary>
    public char Key { get; init; }

    /// <summary>
    /// A presenter script (a VGAGRAPH text) shown as the episode starts; Esc there goes back to
    /// the menu
    /// </summary>
    public string? Briefing { get; init; }

    /// <summary>A presenter script shown when the episode is won</summary>
    public string? EndBriefing { get; init; }

    /// <summary>A movie played when the episode is won, before its end briefing</summary>
    public string? EndMovie { get; init; }
}

/// <summary>
/// What's shown when a cluster is won. The win tally always shows; around it come, in order,
/// the victory frames, the tally, the end text and the end screens, each when set.
/// </summary>
public record ClusterInfo
{
    /// <summary>
    /// The cluster's levels are kept as they were left (Blake Stone's floors, or a hub level and
    /// the levels it leads to): going back to one finds it as the player left it, until the game
    /// leaves the cluster. Levels are left without the level-end screen. The player comes back
    /// where they left, unless they come by an entrance the level has a start for (next-entrance,
    /// or A_ChangeMap's). The switch a level was left by (its elevator's) is kept unthrown, so it
    /// works again coming back.
    /// </summary>
    public bool Hub { get; init; }

    /// <summary>
    /// With hub: the cluster's levels are kept while the player is away in other clusters too
    /// (a safehouse hub with missions of their own clusters: each mission starts afresh every
    /// time it's played, and the hub is found as it was left on coming back). They're forgotten
    /// only when a new game starts. Without it, leaving the cluster forgets them.
    /// </summary>
    public bool KeepWhileAway { get; init; }

    /// <summary>
    /// Article shown after the win tally (Wolf3D's ENDARTn), when set
    /// </summary>
    public string? EndText { get; init; }

    /// <summary>
    /// The end-text comes after the end-screens rather than before them (End of Destiny's
    /// EndSpear: the pictures, then ENDART1)
    /// </summary>
    public bool EndTextLast { get; init; }

    /// <summary>
    /// #RRGGBB the game slowly fades to when the cluster is won, and the victory frames fade
    /// out to; black when unset
    /// </summary>
    public string? VictoryFadeColor { get; init; }

    /// <summary>
    /// Steps the slow fade to victory-fade-color takes, about a screen refresh each (at 60 Hz,
    /// 150 is 2.5 seconds); 300, as Spear's, when unset
    /// </summary>
    public int? VictoryFadeSteps { get; init; }

    /// <summary>
    /// Music over the victory frames
    /// </summary>
    public string? VictoryMusic { get; init; }

    /// <summary>
    /// The win tally counts the cluster's bonus-screen floors played (game-info map bonus-screen:
    /// Wolf3D's secret floors, Spear's boss floors and secret areas) with the rest; left out, as
    /// id's tally did, only the floors with the regular level-end tally count
    /// </summary>
    public bool VictoryCountsBonusFloors { get; init; }

    /// <summary>
    /// Pictures shown one after another on the view color before the win tally (Spear's BJ collapsing)
    /// </summary>
    public List<VictoryFrameInfo> VictoryFrames { get; init; } = [];

    /// <summary>
    /// Full screen pictures shown one after another after the win tally, each faded in with
    /// its own palette (Spear's ending)
    /// </summary>
    public List<EndScreenInfo> EndScreens { get; init; } = [];
}

public record VictoryFrameInfo
{
    /// <summary>The picture</summary>
    public string Pic { get; init; } = null!;

    /// <summary>Its left edge, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>Its top edge, in 320x200 pixels</summary>
    public int Y { get; init; }

    /// <summary>
    /// How long the frame stays up (70 a second)
    /// </summary>
    public int Tics { get; init; }
}

public record EndScreenInfo
{
    /// <summary>The full-screen picture</summary>
    public string Pic { get; init; } = null!;

    /// <summary>
    /// Palette the picture is drawn in; the game palette when unset
    /// </summary>
    public string? Palette { get; init; }

    /// <summary>
    /// Text shown in turn along the bottom of the picture, each until a key is pressed or
    /// caption-tics pass; with none, the picture stays until a key is pressed
    /// </summary>
    public List<string> Captions { get; init; } = [];

    /// <summary>
    /// The captions' color. Color names are looked up in the game palette but drawn in the
    /// screen's own, so a palette index ("208") is usually what's wanted.
    /// </summary>
    public string CaptionColor { get; init; } = "White";

    /// <summary>
    /// Top of the caption area, which is cleared to caption-background before each caption
    /// </summary>
    public int CaptionY { get; init; } = 180;

    /// <summary>The color the caption area is cleared to, from caption-y to the bottom</summary>
    public string CaptionBackground { get; init; } = "0";

    /// <summary>How long each caption stays up unless a key is pressed, in tics (70 a second)</summary>
    public int CaptionTics { get; init; } = 700;
}
