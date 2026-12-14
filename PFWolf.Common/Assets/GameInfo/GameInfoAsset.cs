namespace PFWolf.Assets;

public record GameInfoAsset : Asset
{
    /// <summary>
    /// What every level has unless its maps entry says otherwise: floor and ceiling colors, wall
    /// height, skies, flats, weather, shading and light zones
    /// </summary>
    public DefaultMapInfo DefaultMap { get; init; } = new();

    /// <summary>The skills by id (the name demo-skill gives), easiest first, as the New Game menu lists them</summary>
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

    /// <summary>
    /// How many tiles a pushwall slides, unless something stops it sooner (default 2, Wolf3D's;
    /// End of Destiny's go 3)
    /// </summary>
    public int? PushwallDistance { get; init; }

    /// <summary>
    /// How fast a pushwall slides, as a multiple of Wolf3D's tile per 128 tics (default 1; Blake
    /// Stone's go 4, a tile per 32 tics). 128 must divide by it for a whole number of tics a tile.
    /// </summary>
    public int? PushwallSpeed { get; init; }

    /// <summary>
    /// A pushwall starting to move joins the areas (floor codes) in front of and behind it for good,
    /// and the players' areas are worked out again at once, so enemies in the room it opens onto see
    /// and hear them straight away -- Blake Stone's way (bstone's PushWall calls TransformAreas).
    /// Off (Wolf3D's way, which its demos play back by), the room beyond joins only when a player
    /// steps into it or a door opens or closes.
    /// </summary>
    public bool PushwallJoinsAreas { get; init; }

    /// <summary>
    /// A teleporter wall to another floor (A_Teleport, 0xF4nn) puts the player at that floor's own
    /// start, or where they were left on a floor they've been to -- Planet Strike's way, whose
    /// teleporters don't line up from floor to floor. Off (Aliens of Gold's, bstone's
    /// AlignPlayerOnTransporter), they come out on the same tile they left from.
    /// </summary>
    public bool TeleportToFloorStart { get; init; }

    /// <summary>
    /// Music for the title, demo loop and control panel
    /// </summary>
    public string? IntroMusic { get; init; }

    /// <summary>The screens from the signon to the menu: the intro, then the title loop</summary>
    public TitleSequenceInfo TitleSequence { get; init; } = new();

    /// <summary>
    /// The game's own default controls, by control name (as bindaction and controls.cfg name them:
    /// strafeleft, slot9, am_zoomin): each listed control's keys and buttons, as bindaction takes
    /// them ("A", "Mouse 2", "Pad Y"), in place of the engine's; an empty list leaves it unbound.
    /// They're what a new player starts with and what Reset puts back.
    /// </summary>
    public Dictionary<string, List<string>> DefaultControls { get; init; } = [];

    /// <summary>Music for the high scores screen</summary>
    public string? HighScoresMusic { get; init; }

    /// <summary>
    /// The control panel's music in place of what each menudef plays (a pack built on another
    /// pack's menus, with its own song); the menudefs' own when unset
    /// </summary>
    public string? MenuMusic { get; init; }

    /// <summary>
    /// Secret screens on the main menu (Spear's I+D picture of id): when every one of an egg's
    /// keys is held as a menu choice is made, its screens are shown, then the main menu comes
    /// back to its own music. None by default.
    /// </summary>
    public List<MenuEasterEggInfo> MenuEasterEggs { get; init; } = [];

    /// <summary>
    /// #RRGGBB the screen fades to when leaving the control panel
    /// </summary>
    public string? MenuFadeColor { get; init; }

    // Fade styles (see FadeStyle) are palette, fizzle, melt, mosaic, crossfade, dither, burn,
    // iris, doors, crt, clock, spiral, wipe-left, wipe-right, wipe-up, wipe-down or blinds. Each
    // has a length in tics (70 a second) beside it; a palette fade takes a step every 2 tics or so.

    /// <summary>
    /// How the screen fades out and back in between screens (default palette). Every fade style
    /// here is palette, fizzle, melt, mosaic, crossfade, dither, burn, iris, doors, crt, clock,
    /// spiral, wipe-left, wipe-right, wipe-up, wipe-down or blinds, and each -tics beside one is
    /// its length in tics (70 a second). Iris, doors and crt shut on the color a fade goes to and
    /// open from it; between two pictures (a level's first view) they shut to black and open.
    /// </summary>
    public string? ScreenFadeStyle { get; init; }

    /// <summary>
    /// Length of every screen fade, when set; otherwise each keeps its own (mostly 60 tics)
    /// </summary>
    public int? ScreenFadeTics { get; init; }

    /// <summary>
    /// How the control panel fades out and in (default screen-fade-style)
    /// </summary>
    public string? MenuFadeStyle { get; init; }

    /// <summary>
    /// Length of the control panel's fades (default 20)
    /// </summary>
    public int? MenuFadeTics { get; init; }

    /// <summary>
    /// How the view changes over to red when the player dies, and to the death cam after a
    /// boss dies (default fizzle). Palette has nothing to fade here, so it cuts straight over.
    /// </summary>
    public string? DeathFadeStyle { get; init; }

    /// <summary>
    /// Length of the death fade (default 70)
    /// </summary>
    public int? DeathFadeTics { get; init; }

    /// <summary>
    /// The color the view fades to when the player dies: a color name, #RRGGBB or palette
    /// index (default Maroon)
    /// </summary>
    public string? DeathFadeColor { get; init; }

    /// <summary>
    /// How fast the dead player turns to face their killer, in degrees a tic (default 2)
    /// </summary>
    public int? DeathTurnSpeed { get; init; }

    /// <summary>
    /// How high the dead player's view drops to, as Doom's does, while they turn to face their
    /// killer: in texels above the floor (64 a story, 32 standing; 4-60). Left out, the view
    /// stays where it is, as in Wolf3D.
    /// </summary>
    public int? DeathDropHeight { get; init; }

    /// <summary>
    /// How fast the dead player's view drops, in texels a tic (default 1)
    /// </summary>
    public int? DeathDropSpeed { get; init; }

    /// <summary>
    /// The weapon in hand's height as a share of the view's, standing on the view's bottom edge
    /// (default 1, as Wolf3D; Planet Strike's are drawn at 88 of Aliens of Gold's 128)
    /// </summary>
    public double? WeaponScale { get; init; }

    /// <summary>
    /// The menus' gun cursor (c_cursor1/c_cursor2): "none" leaves it out, the chosen item shown
    /// by its color alone (End of Destiny's HIDEMENUSTUFF). Left out, the gun.
    /// </summary>
    public string? MenuCursor { get; init; }

    /// <summary>
    /// What the Game Options menu's settings are before the player changes them: a mod can turn
    /// looking up and down off, or messages on. Each one left out keeps the engine's default.
    /// </summary>
    public SettingDefaultsInfo SettingDefaults { get; init; } = new();

    /// <summary>The crosshair's color: a color name, #RRGGBB or palette index (default White)</summary>
    public string? CrosshairColor { get; init; }

    /// <summary>
    /// How long the death fade's color stays up before the level restarts or the game ends,
    /// in tics, unless a key is pressed (default 100)
    /// </summary>
    public int? DeathHoldTics { get; init; }

    /// <summary>
    /// How the view appears when a level starts, or restarts after dying (default fizzle)
    /// </summary>
    public string? LevelFadeStyle { get; init; }

    /// <summary>
    /// Length of the level start fade (default 20)
    /// </summary>
    public int? LevelFadeTics { get; init; }

    /// <summary>
    /// Graphic drawn behind the menus in place of their background color, when set
    /// </summary>
    public string? MenuBackdrop { get; init; }

    /// <summary>
    /// The band across the top of the menus and high scores; Wolf3D's when unset
    /// </summary>
    public MenuStripeInfo MenuStripe { get; init; } = new();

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
    /// 0 (or unset) for never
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
    /// The skill (a key in skills) demos are recorded and played back on; the hardest (last)
    /// one when unset. A demo only replays right on the skill it was recorded on.
    /// </summary>
    public string? DemoSkill { get; init; }

    /// <summary>
    /// How the game's demos are laid out: "id" (the default; 3 bytes a frame, each frame 4 tics)
    /// or "jam" (Blake Stone's: 4 bytes a frame, the fourth the frame's tics)
    /// </summary>
    public string? DemoFormat { get; init; }

    /// <summary>
    /// A presenter script (presenter.yaml's message box) shown as a level loads, in place of the
    /// "get psyched" picture: Blake Stone's "Get Ready, Blake!"
    /// </summary>
    public string? LevelStartMessage { get; init; }

    /// <summary>
    /// Whether the level-start-message shows again when a level starts over after a death, the
    /// view then fading in (bstone's GameLoop: "Get Ready, Blake!" on every level load, deaths
    /// included). Off (Wolf3D's): a death's restart shows nothing and the view fizzles in.
    /// </summary>
    public bool LevelStartMessageAfterDeath { get; init; }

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
    /// Asked after a death with lives left, once the player has quick-saved or quick-loaded in
    /// this game: yes loads the quicksave (Blake Stone's "Auto Quick Load?", bstone's pickquick);
    /// never asked when unset
    /// </summary>
    public string? QuickLoadAfterDeath { get; init; }

    /// <summary>
    /// Shown when an enemy hurts the player, while the Attack Info setting is on (Blake Stone's
    /// REBA "attacking:"): a $NAME language key or the text, %k the attacker's tag. None when left out.
    /// </summary>
    public string? AttackMessage { get; init; }

    /// <summary>
    /// Lines of text over the "get psyched" screen, each centred, the first at the top (2 down)
    /// and each next one under it (End of Destiny's "Now entering" and the level's name). %m in a
    /// line is the level's name as the player sees it. None: the picture alone, as Wolf3D's.
    /// </summary>
    public List<LevelStartLine> LevelStartText { get; init; } = [];

    /// <summary>
    /// How long the "get psyched" screen holds, in tics (70 a second), unless a key's pressed:
    /// Wolf3D's 70 when unset (Midnight Assault's "Now entering..." held 3 seconds)
    /// </summary>
    public int? LevelStartTics { get; init; }

    /// <summary>
    /// A presenter script (a VGAGRAPH text) shown in presenter.yaml's message box when an episode
    /// with an end-briefing is won, before the briefing
    /// </summary>
    public string? MissionWonMessage { get; init; }

    /// <summary>
    /// Dying puts the player back as they came into the level (health, score, items), less a
    /// life, as Blake Stone does; otherwise they restart with the starting health and items
    /// </summary>
    public bool DeathRestoresLevelStart { get; init; }

    /// <summary>
    /// Whether the game counts lives. False (Midnight Assault): dying never costs one, so the
    /// level just starts again as often as it takes and the game's never over.
    /// </summary>
    public bool Lives { get; init; } = true;

    /// <summary>
    /// A player stepping into an area (floor code) no open door joins to the one they were in
    /// joins up the areas again from it, so enemies there see and hear them -- walking from one
    /// floor code to another with no door between, or teleporting -- as Midnight Assault does.
    /// Off (Wolf3D's way, which its demos play back by), only doors opening and closing do, so
    /// enemies in an area the player crossed into stay blind and deaf until shot.
    /// </summary>
    public bool AreasFollowPlayer { get; init; }

    /// <summary>
    /// A player stepping into an area (floor code) no open door joins to theirs adds just that area
    /// to the ones enemies see and hear them from, keeping the ones they came from, until the next
    /// door opens or closes works them out afresh -- Blake Stone's way (bstone's Thrust marks
    /// areabyplayer[player->areanumber]), for maps whose rooms run across several floor codes with
    /// no door between. Used when areas-follow-player is off.
    /// </summary>
    public bool AreasMarkPlayer { get; init; }

    /// <summary>
    /// A noise (gunfire, a scream) is still heard through the next tic, so every enemy in an area
    /// joined to the player's hears it, wherever it thinks in the actor list. Off (as the original
    /// games), it's heard only in the tic it was made, by those thinking after whoever made it, so
    /// an enemy placed earlier on the map stays deaf to its neighbours' shots.
    /// </summary>
    public bool NoiseCarriesOver { get; init; }

    /// <summary>
    /// The smallest view size there is (4 to 21, as Change View counts them; 20 = the full
    /// width above the status bar): a smaller one, from the config or Change View, is taken as
    /// this. Blake Stone sets 20, as its view always filled the screen's width (bstone's
    /// viewsize = 20). 0 (unset) leaves every size, down to 4.
    /// </summary>
    public int MinViewSize { get; init; }

    /// <summary>
    /// The weapon in hand ends at most one of its timed frames each tic, however many tics the
    /// tic took (Blake Stone's T_Attack: `if`, where Wolf3D's has `while`), so time left over
    /// carries into the next tic and a slow machine's shots come no sooner. Off, a long tic can
    /// end several frames at once, firing as soon as the time's up.
    /// </summary>
    public bool WeaponFramePerTic { get; init; }

    /// <summary>
    /// While the view turns by itself -- the player dying and turning to face their killer, a
    /// warp out turning away from the teleporter, the victory run's turn toward the way out --
    /// every other actor goes on thinking (enemies chase and shoot, projectiles fly), and the
    /// player can't be hurt meanwhile: Blake Stone's way (bstone's RotateView runs DoActor for each
    /// with godmode on). Off (as Wolf3D), the world holds still while it turns. Playing alone only.
    /// </summary>
    public bool ActorsDuringTurns { get; init; }

    /// <summary>
    /// Leaving a kept (hub) level, by its elevator, a warp or its exit, shuts the first door on a
    /// tile diagonal to the player's (north-west, south-west, north-east, then south-east) in the
    /// level as it's kept, so it's closed coming back: Blake Stone's elevator door (bstone's
    /// ClearNClose). A door with something standing in it, or blown open, is left as it is. Off
    /// (as Wolf3D), the level is kept just as it was left.
    /// </summary>
    public bool CloseDoorOnLeave { get; init; }

    /// <summary>
    /// A sound the player makes pressing use at a wall (any wall, a switch or panel too, but not a
    /// door), every tic it's held, unless it's still sounding from before: Blake Stone's thud
    /// (bstone's Cmd_Use and HITWALLSND). Unset (as Wolf3D), use at a wall makes no sound.
    /// </summary>
    public string? UseWallSound { get; init; }

    /// <summary>
    /// What a player standing in a blast (A_Explode "hurtplayer") takes, whatever the blast deals
    /// to anything else, before the skill's blast-damage-taken and damage-taken: Blake Stone's 20
    /// (bstone's ExplodeFill hurts Blake by EXPLODE_DAMAGE). A blast's playermax still caps it.
    /// 0 (the default): the blast's own damage.
    /// </summary>
    public int BlastPlayerDamage { get; init; }

    /// <summary>
    /// A blast (A_Explode) spreads through a door that's opening or closing, as through an open
    /// one; only a shut door stops it: Blake Stone's way (bstone's ExplodeFill takes any door
    /// that isn't fully closed as open). Off (the default), only an open door lets it through.
    /// On, a blast going off on a door's tile, open or not, does nothing, as one in a wall
    /// (bstone's ExplodeRadius gave up on any tile its tilemap held, doors' too), and it spreads
    /// as bstone's ExplodeFill: depth first (east, west, south, north), hurting on each tile the
    /// player standing there, else the one thing the tile holds.
    /// </summary>
    public bool BlastsThroughMovingDoors { get; init; }

    /// <summary>
    /// A player's missile (A_Missile) flies its frame's tics one at a time, and is stopped at the
    /// first step whose box (ProjSize either way) touches a wall or the tile a solid thing holds:
    /// a shootable one it hurts, any other it just bursts on. Blake Stone's way (bstone's
    /// ProjectileTryMove for the grenade and the anti-plasma cannon's shot), so a fast missile
    /// can't step over an enemy between frames. Off (the default), it moves the whole frame at
    /// once and hits what's within half a projectile's size of where it ends up.
    /// </summary>
    public bool MissilesStepEachTic { get; init; }

    /// <summary>
    /// A class spawned on each shootable thing a blast (A_Explode) hurts, where it stands: Blake
    /// Stone's small burst (bstone's SpawnFlash, from ExplodeFill). None on a cloaked actor
    /// (Planet Strike's) or one with the actor property `blast.noflash` (bstone's floating bombs,
    /// transports and armed detonators, which its ExplodeFill deals with apart). Unset (the
    /// default): no flash.
    /// </summary>
    public string? BlastFlash { get; init; }

    /// <summary>
    /// Items a death gives back as the player had them coming into the level, after the
    /// starting items (Midnight Assault's medkits: oldmedkits). Not with death-restores-level-start,
    /// which puts everything back.
    /// </summary>
    public List<string> DeathKeeps { get; init; } = [];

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

    /// <summary>
    /// The box the menus' questions and messages are shown in (Blake Stone's bevelled one); the
    /// Wolf3D window when unset
    /// </summary>
    public MenuMessageInfo? MenuMessage { get; init; }
}
