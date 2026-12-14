namespace PFWolf.Assets;

/// <summary>
/// Game-info `announcer:` (Gameplay/Announcer.cs): cues for a multiplayer match. A kill streak
/// is how many rivals a player has killed since they last died; each cue under `streaks` is
/// given as a streak reaches its number. As a match ends, the winners get `match-won`, the rest
/// `match-lost`, and everyone `match-draw` when nobody's ahead.
/// </summary>
public record AnnouncerInfo
{
    /// <summary>By a streak's length (3, 5, 10...): the cue as a player's streak reaches it</summary>
    public Dictionary<int, AnnouncerCue> Streaks { get; init; } = [];

    /// <summary>To the winners: the team ahead, the player with the most frags, or everyone who outlasted a Horde</summary>
    public AnnouncerCue? MatchWon { get; init; }

    /// <summary>To everyone but the winners</summary>
    public AnnouncerCue? MatchLost { get; init; }

    /// <summary>To everyone, when the match ends level (the teams' scores, or the top frags, shared)</summary>
    public AnnouncerCue? MatchDraw { get; init; }
}

/// <summary>
/// A sound and a message for an announcer event; either (or both) may be left out. The message is
/// text or a $language key; in a streak's, %p is the player on it and %n its length.
/// </summary>
public record AnnouncerCue
{
    /// <summary>A sound's name (sounds/, or a Wolf3D sound's), heard only by the players it's for, unplaced</summary>
    public string? Sound { get; init; }

    /// <summary>Shown to the players it's for, even with messages off (it's the match's news)</summary>
    public string? Message { get; init; }

    /// <summary>The hud-messages.yaml style the message is shown in</summary>
    public string Style { get; init; } = "Center";

    /// <summary>
    /// A streak's: who it's for: "self" (the player on it; the default), "others" (everyone
    /// else) or "all". A match's cues go to the winners, the rest, or everyone, whatever this says.
    /// </summary>
    public string To { get; init; } = "self";
}

/// <summary>
/// Game-info `objective-markers:` (Ui/ObjectiveMarkerDrawing.cs). Colors are theme color names
/// (colors.yaml), #RRGGBB or palette indexes; the font is a fonts.yaml name. Whether they show at
/// all is the player's Objective Markers setting (setting-defaults objective-markers).
/// </summary>
public record ObjectiveMarkersInfo
{
    /// <summary>A red team's marker (the diamond, an edge arrow, a zone's outline on the automap)</summary>
    public string Red { get; init; } = "#FC0000";

    /// <summary>A blue team's marker</summary>
    public string Blue { get; init; } = "#0000FC";

    /// <summary>Nobody's marker (a hill or point nobody holds)</summary>
    public string Neutral { get; init; } = "#A8A8A8";

    /// <summary>A red team's label</summary>
    public string RedLabel { get; init; } = "#FC5454";

    /// <summary>A blue team's label</summary>
    public string BlueLabel { get; init; } = "#5454FC";

    /// <summary>Nobody's label</summary>
    public string NeutralLabel { get; init; } = "#FCFCFC";

    /// <summary>The ring round each marker</summary>
    public string Outline { get; init; } = "#FCFCFC";

    /// <summary>The ring's other color while a marker flashes (a hill that's just moved, a dropped flag)</summary>
    public string Flash { get; init; } = "#FCFC54";

    /// <summary>How long each of a flashing marker's two colors shows, in tics</summary>
    public int FlashTics { get; init; } = 8;

    /// <summary>How many tiles away a marker is, under its label (over the view only)</summary>
    public bool ShowDistance { get; init; } = true;

    /// <summary>The distance's color</summary>
    public string DistanceColor { get; init; } = "#C0C0C0";

    /// <summary>The labels' and distances' font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>How high over its spot a marker floats in the view, in texels (64 a story)</summary>
    public int Height { get; init; } = 72;
}

/// <summary>
/// Horde (multiplayer): waves of enemies coming at the players, who win by outlasting the
/// lobby's number of waves (or play on until they all die at once). Each wave sends its
/// enemies, a few at a time, from the map's horde spawns (mapdefs) or, without any, open floor
/// out of the players' way; once they're all dead a break follows, when the dead come back.
/// </summary>
public record HordeInfo
{
    /// <summary>
    /// The waves, first to last: each the enemies it sends (class: how many). Past the last,
    /// each wave is the last one again with <see cref="Grow"/> more of each class per wave.
    /// More players bring more: half as many again for each one past the first.
    /// </summary>
    public List<HordeWave> Waves { get; init; } = [];

    /// <summary>How many more of each class every wave past the listed ones brings</summary>
    public int Grow { get; init; } = 2;

    /// <summary>The break between waves (seconds), when dead players can come back</summary>
    public int BreakSeconds { get; init; } = 10;

    /// <summary>Tics between one enemy coming in and the next</summary>
    public int SpawnTics { get; init; } = 35;

    /// <summary>The most of a wave's enemies alive at once; the rest wait their turn</summary>
    public int MaxAlive { get; init; } = 12;

    /// <summary>
    /// With none still to come and this many of a wave's enemies left or fewer, each is marked
    /// over the view and on the automap (objective markers), so the last stragglers can be found; 0 for never
    /// </summary>
    public int MarkLast { get; init; } = 3;
}

/// <summary>A Horde wave: the enemies it sends, by actordefs class</summary>
public record HordeWave
{
    /// <summary>The enemies the wave sends: actordefs class, then how many</summary>
    public Dictionary<string, int> Enemies { get; init; } = [];
}
