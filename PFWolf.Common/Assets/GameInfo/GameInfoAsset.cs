namespace PFWolf.Assets;

public record GameInfoAsset : Asset
{
    /// <summary>
    /// What every level has unless its maps entry says otherwise: floor and ceiling colors, wall
    /// height, skies, flats, weather, shading and light zones
    /// </summary>
    public DefaultMapInfo DefaultMap { get; init; } = new();

    /// <summary>The skills by id (the name demos.skill gives), easiest first, as the New Game menu lists them</summary>
    public Dictionary<string, SkillInfo> Skills { get; init; } = [];

    /// <summary>
    /// The classes a new game can be played as, keyed by actordefs class (Player or one with
    /// Player as a parent), in menu order. The first is the default; none means Player. With
    /// none or one there's no choosing: the game is played as that class.
    /// </summary>
    public Dictionary<string, PlayerClassInfo> PlayerClasses { get; init; } = [];

    /// <summary>
    /// Whether a single-player new game asks which of the player-classes to play as (default
    /// true). False keeps them for the multiplayer lobby's "Play as" only; new games are then
    /// played as the first.
    /// </summary>
    public bool ClassMenu { get; init; } = true;

    /// <summary>
    /// The colors a player can pick to be seen in, playing with others: translations from
    /// translations.yaml, which recolor the player's sprites, in menu order. The first is the
    /// default; none means players are seen in their class's own colors.
    /// </summary>
    public List<string> PlayerColors { get; init; } = [];

    /// <summary>
    /// Named lighten levels (actordefs `lighten` and the lighten(name) frame modifier): fade steps
    /// (of 32) that something darkens less with distance, by name (Blake Stone's partial-bright
    /// lamps), so a game tunes them in one place. "bright" is always unshaded and can't be set.
    /// </summary>
    public Dictionary<string, int> LightenLevels { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Runs of palette colors that rotate while the menus, the elevator and teleporter screens and
    /// the text presenter wait (Blake Stone's CycleColors: the elevator map's player dot flashes
    /// between colors 240 and 241); none by default
    /// </summary>
    public List<PaletteCycleInfo> PaletteCycles { get; init; } = [];

    /// <summary>
    /// What the automap key shows in its place: a picture with the floor's overhead map and stat
    /// bars over the view until a key is pressed (Blake Stone's TAB, bstone's PopupAutoMap); null
    /// for the automap. The automap console command still opens the automap.
    /// </summary>
    public StatsPopupInfo? StatsPopup { get; init; }

    /// <summary>
    /// The automap's stats (shown with setting-defaults' automap-stats, am_stats), a line each down
    /// its top-left corner, each from the stats it names (Gameplay/StatValues.cs). By default the
    /// level's name, its kills, treasure and secrets, each objective's stats line, and the time.
    /// </summary>
    public List<AutomapStatsLine> AutomapStatsLines { get; init; } =
    [
        new() { Text = "{0}", Values = ["level"], Color = "AutomapTitle" },
        new() { Text = "$STR_AM_KILLS", Values = ["kill"] },
        new() { Text = "$STR_AM_TREASURE", Values = ["treasure"] },
        new() { Text = "$STR_AM_SECRETS", Values = ["secret"] },
        new() { Objectives = true },
        new() { Text = "$STR_AM_TIME", Values = ["time"] },
    ];

    /// <summary>The waves of enemies a multiplayer Horde game sends at the players (a map can have its own: MapInfo.Horde)</summary>
    public HordeInfo Horde { get; init; } = new();

    /// <summary>The Horde waves a map sends: its own, else the game's</summary>
    public HordeInfo HordeFor(string? map) =>
        map != null && Maps.TryGetValue(map, out var info) && info.Horde is { } own ? own : Horde;

    /// <summary>Whether a Horde game can be played: the game, or an arena for it, has waves</summary>
    public bool HasHordeWaves =>
        Horde.Waves.Count > 0 || Maps.Values.Any(map => map.Horde is { Waves.Count: > 0 } && map.IsArenaFor("horde"));

    /// <summary>The New Game menu's episodes by id (the name A_Unlock unlocks), in menu order</summary>
    public Dictionary<string, EpisodeInfo> Episodes { get; init; } = [];

    /// <summary>
    /// What's shown when a cluster is won, by its number (the one its maps' cluster gives). A
    /// cluster is a group of levels, as an episode is in Wolf3D.
    /// </summary>
    public Dictionary<int, ClusterInfo> Clusters { get; init; } = [];

    /// <summary>The levels by map name (MAP01): where each one leads, its music, colors and the rest</summary>
    public Dictionary<string, MapInfo> Maps { get; init; } = [];

    /// <summary>
    /// The questions asked when the player quits (text or $language keys), one picked at random
    /// as Wolf3D picked from its nine. With one, it's always that one; with none, the question has no text.
    /// </summary>
    public List<string> EndStrings { get; init; } = [];

    /// <summary>
    /// Kinds of rain and snow a level's weather can name, added to (or replacing) the built-in
    /// rain, heavy-rain, snow and blizzard
    /// </summary>
    public Dictionary<string, WeatherInfo> WeatherTypes { get; init; } = [];

    /// <summary>The signon screen shown as the game starts up</summary>
    public SignonInfo Signon { get; init; } = new();

    /// <summary>How the screen fades between screens, in and out of the menus, as a level starts and as the player dies</summary>
    public FadesInfo Fades { get; init; } = new();

    /// <summary>What happens when the player dies: the view turning and dropping, what's kept, and the quick-load question</summary>
    public DeathInfo Death { get; init; } = new();

    /// <summary>How the menus look: their cursor, backdrop, stripe, message box and easter eggs</summary>
    public MenuInfo Menu { get; init; } = new();

    /// <summary>The music for the title and demo loop, the menus and the high scores</summary>
    public MusicInfo Music { get; init; } = new();

    /// <summary>What's shown as a level starts: the "get psyched" screen's text and length, or a message in its place</summary>
    public LevelStartInfo LevelStart { get; init; } = new();

    /// <summary>How far and fast pushwalls slide, and whether one joins the areas it opens up</summary>
    public PushwallsInfo Pushwalls { get; init; } = new();

    /// <summary>The skill and layout of the game's demos</summary>
    public DemosInfo Demos { get; init; } = new();

    /// <summary>How blasts (A_Explode) hurt the player, spread through doors and flash</summary>
    public BlastsInfo Blasts { get; init; } = new();

    /// <summary>The ways the game plays that differ from Wolf3D's, each off unless set (most of them Blake Stone's)</summary>
    public RulesInfo Rules { get; init; } = new();
    /// <summary>The screens from the signon to the menu: the intro, then the title loop</summary>
    public TitleSequenceInfo TitleSequence { get; init; } = new();

    /// <summary>
    /// The game's own default controls, by control name (as bindaction and controls.cfg name them:
    /// strafeleft, slot9, am_zoomin): each listed control's keys and buttons, as bindaction takes
    /// them ("A", "Mouse 2", "Pad Y"), in place of the engine's; an empty list leaves it unbound.
    /// They're what a new player starts with and what Reset puts back.
    /// </summary>
    public Dictionary<string, List<string>> DefaultControls { get; init; } = [];

    /// <summary>
    /// The weapon in hand's height as a share of the view's, standing on the view's bottom edge
    /// (default 1, as Wolf3D; Planet Strike's are drawn at 88 of Aliens of Gold's 128)
    /// </summary>
    public double? WeaponScale { get; init; }

    /// <summary>
    /// What the Game Options menu's settings are before the player changes them: a mod can turn
    /// looking up and down off, or messages on. Each one left out keeps the engine's default.
    /// </summary>
    public SettingDefaultsInfo SettingDefaults { get; init; } = new();

    /// <summary>The crosshair's color: a color name, #RRGGBB or palette index (default White)</summary>
    public string? CrosshairColor { get; init; }

    /// <summary>
    /// The messages shown over the view (hud-messages.yaml): whether they're on until the
    /// player says otherwise, and the style each kind is shown in when its actor or door
    /// doesn't give one
    /// </summary>
    public HudMessagesInfo HudMessages { get; init; } = new();

    /// <summary>
    /// How the high scores screen is laid out; Wolf3D's layout when unset
    /// </summary>
    public HighScoresInfo HighScores { get; init; } = new();

    /// <summary>
    /// The player gets an extra life each time their score passes another this many points;
    /// 0 (or unset) for never. A skill's own extra-life-score goes before it.
    /// </summary>
    public int ExtraLifeScore { get; init; }

    /// <summary>
    /// Going unseen and in disguise (Gameplay/Stealth.cs): its messages, how long a suspicious
    /// enemy waits for papers, and how far off it stops caring. Defaults are Midnight Assault's.
    /// </summary>
    public StealthInfo Stealth { get; init; } = new();

    /// <summary>
    /// Kills in quick succession (Gameplay/KillChains.cs): how close together they count, the
    /// messages and the prizes by the chain's length. None when unset.
    /// </summary>
    public KillChainInfo KillChain { get; init; } = new();

    /// <summary>
    /// A level's bonuses for getting all of something (Gameplay/LevelBonuses.cs): Blake Stone's
    /// "ALL ENEMY DESTROYED!" and the like, each with its points, message and sound. None when unset.
    /// </summary>
    public LevelBonusesInfo LevelBonuses { get; init; } = new();

    /// <summary>
    /// How the weapon in hand changes besides the player picking one (Gameplay/PlayerWeapons.cs,
    /// WeaponInHand.cs): what's taken up when the picked weapon can't fire, whether the picked one
    /// comes back with ammo, which pickups are taken in hand, and the messages for each. Wolf3D's
    /// way when unset.
    /// </summary>
    public WeaponSwitchingInfo WeaponSwitching { get; init; } = new();

    /// <summary>
    /// How many weapons a player can carry at a time (Gameplay/PlayerWeapons.cs), and whether use
    /// swaps the one in hand for one on the floor. No limit when unset.
    /// </summary>
    public WeaponLimitInfo WeaponLimit { get; init; } = new();

    /// <summary>
    /// The weapons a player picks from as a new game starts (Gameplay/Loadouts.cs). No picking when unset.
    /// </summary>
    public LoadoutInfo Loadout { get; init; } = new();

    /// <summary>
    /// What players hear (and see) as their kill streaks grow in a versus game and as a match
    /// ends (Gameplay/Announcer.cs). Nothing when unset.
    /// </summary>
    public AnnouncerInfo Announcer { get; init; } = new();

    /// <summary>
    /// How a puzzle's panel looks over the view (Gameplay/Puzzles.cs: a script's game.puzzle):
    /// its frame, colors and fonts. The menu's window in its colors when unset.
    /// </summary>
    public PuzzlePanelInfo PuzzlePanel { get; init; } = new();

    /// <summary>
    /// How a match's objective markers look, over the view and on the automap
    /// (Ui/ObjectiveMarkerDrawing.cs): their colors, font, height and flashing
    /// </summary>
    public ObjectiveMarkersInfo ObjectiveMarkers { get; init; } = new();

    /// <summary>
    /// With Sound Muffling on (setting-defaults sound-muffling, s_muffle), what each shut door
    /// between a placed sound and the player leaves of it, 0 to 1 (Gameplay/SoundMuffling.cs):
    /// 0.35 when unset. At most three doors count; an area no door path reaches counts as three.
    /// </summary>
    public float? SoundMuffle { get; init; }

    /// <summary>
    /// What a new game's first level says once its view is up, in presenter.yaml's message box
    /// over the view (Blake Stone's "You must find the RED access card..."); none when unset
    /// </summary>
    public QuickInstructionsInfo? QuickInstructions { get; init; }

    /// <summary>
    /// The pause key's screen: a message in presenter.yaml's message box in place of the "paused"
    /// picture, and the sound effects paused with the music (Blake Stone's "Game Paused / Press
    /// any key to resume.", bstone's PAUSED_MSG); the picture and music only when unset
    /// </summary>
    public PauseInfo? Pause { get; init; }

    /// <summary>
    /// The secret cheat codes in play, out of the console: keys held together (Wolf3D's M-L-I
    /// and B-A-T) or typed in order then Enter (Blake Stone's J-A-M), and what each does. Unset,
    /// Wolf3D's MLI and BAT; an empty list, none.
    /// </summary>
    public List<CheatCodeInfo>? Cheats { get; init; }

    /// <summary>
    /// Shown when an enemy hurts the player, while the Attack Info setting is on (Blake Stone's
    /// REBA "attacking:"): a $NAME language key or the text, %k the attacker's tag. None when left out.
    /// </summary>
    public string? AttackMessage { get; init; }

    /// <summary>
    /// A presenter script (a VGAGRAPH text) shown in presenter.yaml's message box when an episode
    /// with an end-briefing is won, before the briefing
    /// </summary>
    public string? MissionWonMessage { get; init; }

    /// <summary>
    /// Whether the game counts lives. False (Midnight Assault): dying never costs one, so the
    /// level just starts again as often as it takes and the game's never over.
    /// </summary>
    public bool Lives { get; init; } = true;

    /// <summary>
    /// The smallest view size there is (4 to 21, as Change View counts them; 20 = the full
    /// width above the status bar): a smaller one, from the config or Change View, is taken as
    /// this. Blake Stone sets 20, as its view always filled the screen's width (bstone's
    /// viewsize = 20). 0 (unset) leaves every size, down to 4.
    /// </summary>
    public int MinViewSize { get; init; }

    /// <summary>
    /// Level objectives by name (Gameplay/Objectives.cs): things a level counts and the player
    /// completes (switches with `objective`, actors with an `objective` property, A_CompleteObjective),
    /// with their messages, and whether the exits wait for them (Midnight Assault's sabotage
    /// targets and goal enemies)
    /// </summary>
    public Dictionary<string, ObjectiveInfo> Objectives { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// A presenter script (a VGAGRAPH text) F1 shows in presenter.yaml's briefing window, in
    /// place of Wolf3D's help article
    /// </summary>
    public string? HelpText { get; init; }

    /// <summary>
    /// How articles (Read This, end texts, briefings shown as articles) lay out their pages: the
    /// pictures framing every page, the text's margins and color, and the page number. Wolf3D's
    /// help window by default.
    /// </summary>
    public ArticleInfo Article { get; init; } = new();

    /// <summary>
    /// What's shown when the game is lost, the last life gone, before the high scores (Blake
    /// Stone's transmission from Goldfire); nothing when unset
    /// </summary>
    public LoseScreenInfo? LoseScreen { get; init; }

}
