namespace PFWolf.Assets;

/// <summary>
/// A solid band with a line under it, both measured down from the top the menu asks for
/// </summary>
public record MenuStripeInfo
{
    /// <summary>How tall the band is, in pixels</summary>
    public int Height { get; init; } = 24;

    /// <summary>The band's color: a color name, #RRGGBB or palette index</summary>
    public string Color { get; init; } = "Black";

    /// <summary>
    /// Row of the line, counted from the band's top
    /// </summary>
    public int LineY { get; init; } = 22;

    /// <summary>The line's color</summary>
    public string LineColor { get; init; } = "STRIPE";
}

/// <summary>
/// game-info setting-defaults: the Game Options menu's settings before the player chooses. null
/// keeps the engine's default (given with each). The player's own choice, once made, wins over
/// these until they set it back with the setting's console command and `default` (`freelook
/// default`); each setting's command is given with it.
/// </summary>
public record SettingDefaultsInfo
{
    /// <summary>
    /// Whether the player can look up and down at all: the look keys, a controller's right stick
    /// and mouse look (default true; freelook. m_look stays the player's separate mouse choice)
    /// </summary>
    public bool? Look { get; init; }

    /// <summary>Messages over the view, in hud-messages' styles (default false; msg_enabled)</summary>
    public bool? Messages { get; init; }

    /// <summary>The automap's level name, kills, treasure, secrets and time (default true; am_stats)</summary>
    public bool? AutomapStats { get; init; }

    /// <summary>Each new level saving itself as it starts (default true; autosave)</summary>
    public bool? Autosave { get; init; }

    /// <summary>The weapon in hand bobbing as the player walks (default false, Planet Strike's true; weaponbob)</summary>
    public bool? WeaponBob { get; init; }

    /// <summary>
    /// The weapon bob swinging side to side in an arc, dipping in the middle, as Doom's; off, it
    /// springs up and down as Planet Strike's (default false; weaponbob_sway)
    /// </summary>
    public bool? WeaponBobSway { get; init; }

    /// <summary>The status bar heart monitor's beats heard (heart-monitor beat-sound; default false; s_heartbeat)</summary>
    public bool? HeartbeatSound { get; init; }

    /// <summary>A match mode's objectives (the hill, control points, flags) marked over the view, through walls and at its edges (default true; hud_markers)</summary>
    public bool? ObjectiveMarkers { get; init; }

    /// <summary>
    /// Sounds placed in the world (an enemy's, a door's beyond, a looping machine) quieter for each
    /// shut door between them and the player, as game-info sound-muffle says (default false, as
    /// stock Wolf3D sounds the same through doors; s_muffle)
    /// </summary>
    public bool? SoundMuffling { get; init; }

    /// <summary>The view dipping with the steps of a vehicle that walks, where it has a vehicle.eyebob (default true; vehiclebob)</summary>
    public bool? VehicleViewBob { get; init; }

    /// <summary>Running without holding Run; holding it walks (default false; alwaysrun)</summary>
    public bool? AlwaysRun { get; init; }

    /// <summary>A crosshair in the middle of the view, in crosshair-color (default false; crosshair)</summary>
    public bool? Crosshair { get; init; }

    /// <summary>Levels shaded with their fog, night and light zones; off, everything at full light (default true; r_lighting)</summary>
    public bool? Lighting { get; init; }

    /// <summary>Who's attacking the player shown as game-info's attack-message (default true; msg_attackinfo)</summary>
    public bool? AttackInfo { get; init; }

    /// <summary>Ceiling flats drawn; off, the plain ceiling color (default true; r_ceilings)</summary>
    public bool? ShowCeilings { get; init; }

    /// <summary>Floor flats drawn; off, the plain floor color (default true; r_floors)</summary>
    public bool? ShowFloors { get; init; }
}

/// <summary>
/// The high scores screen: a title picture and column headings over the menu stripes, then a
/// row every 16 pixels of name, level and score. The defaults are Wolf3D's layout.
/// </summary>
public record HighScoresInfo
{
    /// <summary>
    /// The pictures drawn over the stripes (or frame), in order: Wolf3D's title and column
    /// headings by default (Spear's headings are part of its title picture); none for a screen
    /// headed by labels alone
    /// </summary>
    public List<PicPlacement> Pics { get; init; } =
    [
        new() { Pic = "HighScores", X = 48, Y = 0 },
        new() { Pic = "C_Name", X = 4 * 8, Y = 68 },
        new() { Pic = "C_Level", X = 20 * 8, Y = 68 },
        new() { Pic = "C_Score", X = 28 * 8, Y = 68 },
    ];

    /// <summary>The rows' font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>The rows' color</summary>
    public string Color { get; init; } = "White";

    /// <summary>
    /// Top of the first row
    /// </summary>
    public int RowY { get; init; } = 76;

    /// <summary>Where the names start</summary>
    public int NameX { get; init; } = 4 * 8;

    /// <summary>
    /// Where the level number ends; with show-episode, "E#/L" goes before it and it ends 6 pixels short
    /// </summary>
    public int LevelRight { get; init; } = 22 * 8;

    /// <summary>The level is written E#/L#, its episode first; false for the level number alone</summary>
    public bool ShowEpisode { get; init; } = true;

    /// <summary>
    /// Drawn in place of the level for a score from a game that was won (Spear's C_WonSpear)
    /// </summary>
    public string? WonPic { get; init; }

    /// <summary>Where the score ends (scores are right-aligned)</summary>
    public int ScoreRight { get; init; } = 34 * 8 - 8;

    /// <summary>
    /// Text color the new high score's name is typed in
    /// </summary>
    public string EntryColor { get; init; } = "White";

    /// <summary>
    /// Color behind the name being typed
    /// </summary>
    public string EntryBackground { get; init; } = "BORDCOLOR";

    /// <summary>
    /// Width of a bar in entry-background drawn behind the name before typing; none when 0
    /// </summary>
    public int EntryBarWidth { get; init; }

    /// <summary>
    /// How wide the typed name can get
    /// </summary>
    public int EntryWidth { get; init; } = 100;

    /// <summary>How many scores there are (default 7, or as many as the defaults)</summary>
    public int? Count { get; init; }

    /// <summary>The scores a new player's table starts with, top first; Wolf3D's when empty</summary>
    public List<HighScoreDefault> Defaults { get; init; } = [];

    /// <summary>
    /// A menudef whose components are drawn as the screen's frame (Blake Stone's LINC terminal),
    /// in place of the menu stripes; its pics are still drawn
    /// </summary>
    public string? Frame { get; init; }

    /// <summary>
    /// A menudef whose components are drawn over the screen while a new score's name is typed
    /// (Blake Stone's help line turning to "ENTER YOUR NAME AND PRESS ENTER"); none when unset
    /// </summary>
    public string? EntryFrame { get; init; }

    /// <summary>Text drawn over the frame, such as column headings</summary>
    public List<HighScoreLabel> Labels { get; init; } = [];

    /// <summary>Pixels from one row to the next</summary>
    public int RowHeight { get; init; } = 16;

    /// <summary>A shadow color for the rows' text, one pixel right and down; none when unset</summary>
    public string? Shadow { get; init; }

    /// <summary>Whether the level column shows</summary>
    public bool ShowLevel { get; init; } = true;

    /// <summary>Where the ratio column ends (Blake Stone's mission ratio); no column when 0</summary>
    public int RatioRight { get; init; }

    /// <summary>
    /// A finished game's score isn't ranked while the debug keys are on: refuse-sound plays and
    /// the high scores aren't shown (Blake Stone's "check for cheaters", bstone's CheckHighScore)
    /// </summary>
    public bool RefuseInDebug { get; init; }

    /// <summary>What plays when refuse-in-debug turns a score away; none when unset</summary>
    public string? RefuseSound { get; init; }

    /// <summary>
    /// A score above this is drawn in big-score-color, its row's ratio too (Blake Stone's
    /// HIGHLIGHT+1 over 9,999,999); none when unset
    /// </summary>
    public int? BigScore { get; init; }

    /// <summary>The color for scores above big-score</summary>
    public string? BigScoreColor { get; init; }

    /// <summary>
    /// In place of the score table, a row for each of these episodes with its levels' bests from
    /// records.cfg (Midnight Assault's awards); a finished game then has no name to type, the
    /// screen is just shown
    /// </summary>
    public HighScoresEpisodes? Episodes { get; init; }
}

/// <summary>
/// The high scores as each episode's best (Midnight Assault's DrawAwardsScreen): its name, its
/// levels' times added up, and lines of its stats as a menu stats-panel has them (percentages
/// averaged with a level never finished as nothing); the incomplete text in their place where
/// none of its levels has been finished. Names and labels are in the screen's color, the time and
/// values in value-color.
/// </summary>
public record HighScoresEpisodes
{
    /// <summary>The rows, top first</summary>
    public List<HighScoresEpisodeRow> Rows { get; init; } = [];

    /// <summary>Top of the first row</summary>
    public int Y { get; init; } = 54;

    /// <summary>Pixels from one row's top to the next</summary>
    public int RowHeight { get; init; } = 40;

    /// <summary>Where the episode's name goes</summary>
    public int NameX { get; init; } = 20;

    /// <summary>Where the time goes (h:mm:ss); no time when below 0</summary>
    public int TimeX { get; init; } = 152;

    /// <summary>Where the stats' labels go</summary>
    public int LabelX { get; init; } = 222;

    /// <summary>Where the stats' values go</summary>
    public int ValueX { get; init; } = 280;

    /// <summary>The time's and the values' color; the screen's when unset</summary>
    public string? ValueColor { get; init; }

    /// <summary>The stats, each a label and a value (as a stats-panel line's) at y from the row's top</summary>
    public List<HighScoresEpisodeLine> Lines { get; init; } = [];

    /// <summary>Shown at label-x for an episode none of whose levels has been finished</summary>
    public string Incomplete { get; init; } = "Incomplete";
}

public record HighScoresEpisodeRow
{
    /// <summary>The episode (game-info episodes key)</summary>
    public string Episode { get; init; } = "";

    /// <summary>The name shown; the episode's own when unset</summary>
    public string? Name { get; init; }
}

public record HighScoresEpisodeLine
{
    /// <summary>The stat's label</summary>
    public string Label { get; init; } = "";

    /// <summary>time, kill, secret or objective.NAME (its percentage; with count, how many)</summary>
    public string Value { get; init; } = "";

    /// <summary>Shows how many rather than a percentage</summary>
    public bool Count { get; init; }

    /// <summary>From the row's top</summary>
    public int Y { get; init; }
}

/// <summary>A score a new player's high score table starts with</summary>
public record HighScoreDefault
{
    /// <summary>The name shown</summary>
    public string Name { get; init; } = "";

    /// <summary>The score</summary>
    public int Score { get; init; } = 10000;

    /// <summary>The level (floor number) it was reached on</summary>
    public int Level { get; init; } = 1;
}

/// <summary>Text drawn on the high scores screen, such as a column heading</summary>
public record HighScoreLabel
{
    /// <summary>The text, or a $language key</summary>
    public string Text { get; init; } = "";

    /// <summary>Where it starts across, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>Where it starts down, in 320x200 pixels</summary>
    public int Y { get; init; }

    /// <summary>Its font; the rows' when left out</summary>
    public string? Font { get; init; }

    /// <summary>Its color; the rows' when left out</summary>
    public string? Color { get; init; }
}

/// <summary>
/// The menus' message and question box (Blake Stone's): a bevelled box in its hi, med and lo
/// colors, with the text in color over a shadow. Or, with window, Wolf3D's window in those
/// colors (a mod that recolored it, as Midnight Assault). Colors are color names, #RRGGBB or
/// palette indices.
/// </summary>
public record MenuMessageInfo
{
    /// <summary>
    /// Wolf3D's window (its DrawWindow and DrawOutline) rather than the bevel: filled with med,
    /// its top and left edges hi and its bottom and right lo, a pixel wider and taller
    /// </summary>
    public bool Window { get; init; }

    /// <summary>The text's font</summary>
    public string Font { get; init; } = "LargeFont";

    /// <summary>The text's color</summary>
    public string Color { get; init; } = "White";

    /// <summary>The text's shadow, one pixel right and down; none for no shadow</summary>
    public string Shadow { get; init; } = "Black";

    /// <summary>The bevel's light edge</summary>
    public string Hi { get; init; } = "White";

    /// <summary>The box's face, behind the text</summary>
    public string Med { get; init; } = "Grey";

    /// <summary>The bevel's dark edge</summary>
    public string Lo { get; init; } = "Black";
}

/// <summary>
/// Game-info `puzzle-panel:` (Gameplay/Puzzles.cs). Colors are theme color names (colors.yaml),
/// #RRGGBB or palette indexes; fonts are fonts.yaml names.
/// </summary>
public record PuzzlePanelInfo
{
    /// <summary>
    /// What's drawn round the puzzle: "menu" (the menus' window: background, with a border in
    /// border and border-shadow), "none", or a picture's name, drawn at the frame's top left
    /// (make it the frame's size)
    /// </summary>
    public string Frame { get; init; } = "menu";

    /// <summary>The window's inside (frame: menu)</summary>
    public string Background { get; init; } = "BKGDCOLOR";

    /// <summary>The window's bottom and right edges (frame: menu)</summary>
    public string Border { get; init; } = "BORD2COLOR";

    /// <summary>The window's top and left edges (frame: menu)</summary>
    public string BorderShadow { get; init; } = "DEACTIVE";

    /// <summary>The puzzle's title, over its panel</summary>
    public string TitleFont { get; init; } = "SmallFont";

    /// <summary>The title's color</summary>
    public string TitleColor { get; init; } = "READHCOLOR";

    /// <summary>The font a puzzle's game.drawtext prints in when it names none</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>The color a puzzle's game.drawtext prints in when it names none</summary>
    public string TextColor { get; init; } = "TEXTCOLOR";

    /// <summary>How bright the view behind stays: 0 (black) to 1 (not dimmed)</summary>
    public double Dim { get; init; } = 0.5;
}
