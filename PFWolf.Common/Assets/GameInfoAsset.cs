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

/// <summary>What the pause key shows and stops (game-info pause)</summary>
public record PauseInfo
{
    /// <summary>A presenter script shown in presenter.yaml's message box in place of the "paused" picture</summary>
    public string? Message { get; init; }

    /// <summary>The presenter font (presenter.yaml fonts) the message is in; the message box's own when unset</summary>
    public int? Font { get; init; }

    /// <summary>The sound effects playing stop while paused, and go on after (not only the music)</summary>
    public bool Sounds { get; init; }
}

/// <summary>
/// A new game's quick instructions (bstone's ShowQuickInstructions): text shown over the first
/// level's view; with no key pressed in tics, then shown in its place until one is
/// </summary>
public record QuickInstructionsInfo
{
    /// <summary>The text (a texts/ or VGAGRAPH text, a presenter script) shown first</summary>
    public string? Text { get; init; }

    /// <summary>The text shown, and waiting for a key, when none's pressed while the first is up (its "Press a key." one); none when unset</summary>
    public string? Then { get; init; }

    /// <summary>How long the first waits for a key, in tics (default 120)</summary>
    public int? Tics { get; init; }
}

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
/// game-info's title-sequence: the screens from the signon to the menu (Ui/TitleScreens.cs): the
/// intro once, then the loop round and round until a key goes to the menu (Tab held as it does
/// records a demo instead), and the quit screens after quitting from the menu. A child pack or
/// mod that gives one of the lists replaces that whole list, as lists always are; the others are kept.
/// </summary>
public record TitleSequenceInfo
{
    /// <summary>
    /// Screens shown once the quit question is answered yes, before the game closes (Blake Stone
    /// v3.0 shareware's order screens); a key goes to the next one. None by default.
    /// </summary>
    public List<TitleScreenInfo> Quit { get; init; } = [];

    /// <summary>Screens shown once as the game starts; a key goes to the next one unless a screen's on-key says otherwise</summary>
    public List<TitleScreenInfo> Intro { get; init; } = [];

    /// <summary>
    /// Screens shown over and over until a key goes to the menu (unless a screen's on-key says
    /// otherwise). Played to intro-music when nothing else is playing.
    /// </summary>
    public List<TitleScreenInfo> Loop { get; init; } = [];
}

/// <summary>
/// One of game-info's menu-easter-eggs: keys that, all held as a main menu choice is made (an
/// item picked or Esc, as id's Spear checks after HandleMenu), show screens before the choice is
/// carried out
/// </summary>
public record MenuEasterEggInfo
{
    /// <summary>The keys to hold, by name as bindaction takes them ("I", "D", "Left Shift")</summary>
    public List<string> Keys { get; init; } = [];

    /// <summary>
    /// The screens shown, as title-sequence screens are; a key goes to the next one. The keys
    /// have to be let go before a key counts, as id's waits for I and D to come up.
    /// </summary>
    public List<TitleScreenInfo> Screens { get; init; } = [];
}

/// <summary>What a key does on a title-sequence screen (its on-key)</summary>
public enum TitleKeyAction
{
    /// <summary>Goes on to the next screen (the intro's default)</summary>
    Next,

    /// <summary>Leaves for the menu (the loop's default)</summary>
    Menu,

    /// <summary>Skips the rest of the intro into the loop</summary>
    EndIntro,

    /// <summary>Completes the screen's effect (its fizzle) and holds on; a key after that does the list's default</summary>
    Finish,

    /// <summary>Keys do nothing: the screen runs its full time</summary>
    Ignore,
}

public static class TitleKeyActions
{
    /// <summary>The on-key names, as written in game-info</summary>
    public static readonly IReadOnlyDictionary<string, TitleKeyAction> Names = new Dictionary<string, TitleKeyAction>(StringComparer.OrdinalIgnoreCase)
    {
        ["next"] = TitleKeyAction.Next,
        ["menu"] = TitleKeyAction.Menu,
        ["end-intro"] = TitleKeyAction.EndIntro,
        ["finish"] = TitleKeyAction.Finish,
        ["ignore"] = TitleKeyAction.Ignore,
    };

    /// <summary>The action an on-key names; false for an unset or unknown one</summary>
    public static bool TryParse(string? name, out TitleKeyAction action)
    {
        action = default;
        return !string.IsNullOrWhiteSpace(name) && Names.TryGetValue(name.Trim(), out action);
    }
}

/// <summary>
/// One of game-info's title-sequence screens. It's a movie, a demo, or else drawn from a
/// background color (or the menu's background and stripe), the high scores, pictures, lines of
/// text and presenter text (each when set, in that order), then held for its seconds, until its
/// music ends or until a key. A screen with pictures the game has none of is left out.
/// </summary>
public record TitleScreenInfo
{
    /// <summary>
    /// What a key does here (next, menu, end-intro, finish, ignore); the list's default when
    /// unset (next in the intro, menu in the loop). A movie has no effect to finish, so there
    /// finish does the default; a demo always ends on a key, so there ignore does too.
    /// </summary>
    public string? OnKey { get; init; }

    /// <summary>A movie to play (gamepack-info's JamMovieFileLoader names them)</summary>
    public string? Movie { get; init; }

    /// <summary>
    /// Plays the next demo the game has of DEMO0-DEMO9, in turn; with none, the screen is left out
    /// </summary>
    public bool Demo { get; init; }

    /// <summary>Fills the screen first: a color name, #RRGGBB or palette index</summary>
    public string? Background { get; init; }

    /// <summary>Draws the control panel's background (menu-backdrop, or its border color) in place of a background</summary>
    public bool MenuBackground { get; init; }

    /// <summary>Draws the menu's stripe (game-info menu-stripe) across the screen at this y</summary>
    public int? Stripe { get; init; }

    /// <summary>Text printed at points on the screen (Wolf3D's non-shareware notice)</summary>
    public List<TitleLineInfo> Lines { get; init; } = [];

    /// <summary>Draws the high scores table</summary>
    public bool HighScores { get; init; }

    /// <summary>
    /// Pictures drawn in order, each with its top left corner at x, y (Spear's title is two
    /// halves, Midnight Assault's credits page several pictures). One the game hasn't got is
    /// skipped; when it has none of them, the screen is left out. A picture that's an animdefs
    /// animation plays while the screen is held, from its first frame once the screen has faded
    /// in (one that ends in stop plays once and holds its last frame), but not under a fizzle-pic.
    /// </summary>
    public List<PicPlacement> Pics { get; init; } = [];

    /// <summary>Presenter text printed into a window</summary>
    public TitleTextInfo? Text { get; init; }

    /// <summary>The palette the screen fades in with; the game palette when unset</summary>
    public string? Palette { get; init; }

    /// <summary>Music started as the screen shows; what's playing carries on when unset</summary>
    public string? Music { get; init; }

    /// <summary>false plays the music once</summary>
    public bool MusicLoop { get; init; } = true;

    /// <summary>Stops the music as the screen shows</summary>
    public bool StopMusic { get; init; }

    /// <summary>How long the screen stays up, unless a key is pressed (0, the default: not held at all)</summary>
    public double Seconds { get; init; }

    /// <summary>Stays up until the music ends, unless a key is pressed; with music off, for its seconds</summary>
    public bool UntilMusicEnds { get; init; }

    /// <summary>
    /// Stays up until its pictures' play-once animations (animdefs, ending in stop) have all
    /// played, then for its seconds more on their last frames, unless a key is pressed; with no
    /// play-once animation among its pictures, for its seconds
    /// </summary>
    public bool UntilAnimationEnds { get; init; }

    /// <summary>Stays up until a key is pressed, however long (its seconds are ignored, and so is on-key ignore)</summary>
    public bool WaitForKey { get; init; }

    /// <summary>#RRGGBB the screen fades to before it's shown (Blake Stone's blue)</summary>
    public string? FadeFrom { get; init; }

    /// <summary>#RRGGBB the screen fades to when it's done, before black (Blake Stone's red flash)</summary>
    public string? FadeTo { get; init; }

    /// <summary>
    /// A picture the screen fizzles over to once it's faded in, before it's held (Planet Strike's
    /// title). A key during the fizzle does the screen's on-key: finish shows the picture at once.
    /// </summary>
    public string? FizzlePic { get; init; }

    /// <summary>Tics the fizzle takes</summary>
    public int FizzleTics { get; init; } = 70;
}

/// <summary>Text printed on a title screen from x, y; a \n in it comes back to x on the next line</summary>
public record TitleLineInfo
{
    /// <summary>The text</summary>
    public string Text { get; init; } = "";

    /// <summary>Where it starts across, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>Where it starts down, in 320x200 pixels</summary>
    public int Y { get; init; }

    /// <summary>The font; the menu font (LargeFont) when unset</summary>
    public string? Font { get; init; }

    /// <summary>A color name (such as the menus' HIGHLIGHT), #RRGGBB or palette index</summary>
    public string Color { get; init; } = "HIGHLIGHT";
}

/// <summary>Presenter text on a title screen: a VGAGRAPH text, its window and colors (palette indices)</summary>
public record TitleTextInfo
{
    /// <summary>The VGAGRAPH text to present</summary>
    public string Script { get; init; } = "";

    /// <summary>The window's left edge, in 320x200 pixels</summary>
    public int X1 { get; init; }

    /// <summary>The window's top edge</summary>
    public int Y1 { get; init; }

    /// <summary>The window's right edge</summary>
    public int X2 { get; init; } = 319;

    /// <summary>The window's bottom edge</summary>
    public int Y2 { get; init; } = 199;

    /// <summary>The font number (presenter.yaml fonts) the text starts in</summary>
    public int Font { get; init; }

    /// <summary>The text's color until the script changes it</summary>
    public int Color { get; init; }

    /// <summary>The window's color, filled in first (a script's ^BC changes it)</summary>
    public int Background { get; init; }

    /// <summary>The light top and left edges of boxes the script draws (^LC changes it)</summary>
    public int Light { get; init; }

    /// <summary>The dark bottom and right edges of boxes the script draws (^DC changes it)</summary>
    public int Dark { get; init; }

    /// <summary>The color of shadowed text's shadow and boxes' drop shadows (^SC changes it)</summary>
    public int Shadow { get; init; }
}

/// <summary>
/// The screen shown when the game is lost: a picture, with presenter text typed out a letter at
/// a time into a window on it (a key prints the rest), scrolling as it fills. Colors are
/// palette indices.
/// </summary>
public record LoseScreenInfo
{
    /// <summary>The full-screen picture the window is on; a black screen when left out</summary>
    public string? Pic { get; init; }

    /// <summary>The VGAGRAPH text typed out</summary>
    public string Script { get; init; } = "";

    /// <summary>The window's left edge, in 320x200 pixels</summary>
    public int X1 { get; init; }

    /// <summary>The window's top edge</summary>
    public int Y1 { get; init; }

    /// <summary>The window's right edge</summary>
    public int X2 { get; init; } = 319;

    /// <summary>The window's bottom edge</summary>
    public int Y2 { get; init; } = 199;

    /// <summary>The font number (presenter.yaml fonts) the text starts in</summary>
    public int Font { get; init; }

    /// <summary>The text's color until the script changes it</summary>
    public int Color { get; init; }

    /// <summary>The window's color, filled in first (a script's ^BC changes it)</summary>
    public int Background { get; init; }

    /// <summary>The light top and left edges of boxes the script draws (^LC changes it)</summary>
    public int Light { get; init; }

    /// <summary>The dark bottom and right edges of boxes the script draws (^DC changes it)</summary>
    public int Dark { get; init; }

    /// <summary>The color of shadowed text's shadow and boxes' drop shadows (^SC changes it)</summary>
    public int Shadow { get; init; }

    /// <summary>Tics between letters</summary>
    public int PrintDelay { get; init; } = 2;

    /// <summary>Played as each letter is typed</summary>
    public string? TypeSound { get; init; }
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

/// <summary>A picture drawn with its top left corner at x, y</summary>
public record PicPlacement
{
    /// <summary>The picture</summary>
    public string Pic { get; init; } = "";

    /// <summary>Its left edge, in 320x200 pixels</summary>
    public int X { get; init; }

    /// <summary>Its top edge, in 320x200 pixels</summary>
    public int Y { get; init; }
}

public record SignonInfo
{
    /// <summary>The full-screen picture shown while the game starts up</summary>
    public string? Pic { get; init; }

    /// <summary>
    /// Wait for "Press a key" before continuing, instead of a short pause
    /// </summary>
    public bool PressAKey { get; init; }

    /// <summary>The "Press a key" prompt's color (Wolf3D's bright yellow)</summary>
    public string PromptColor { get; init; } = "Bright Yellow";

    /// <summary>The color of "Working..." once a key's pressed (Wolf3D's lime)</summary>
    public string WorkingColor { get; init; } = "Lime";

    /// <summary>
    /// Text at the right end of the prompt's line, in the prompt's color (Midnight Assault's
    /// version, "v1.00.0"); none when unset
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// The open area of the pic the startup info (engine, game, mods, video, input, sound,
    /// content, warnings) is printed in; none is printed when left out
    /// </summary>
    public SignonTextArea? TextArea { get; init; }
}

/// <summary>Where the signon's startup info goes, in 320x200 coordinates, and its colors</summary>
public record SignonTextArea
{
    /// <summary>The area's left edge</summary>
    public int X { get; init; }

    /// <summary>The area's top edge</summary>
    public int Y { get; init; }

    /// <summary>The area's width</summary>
    public int Width { get; init; }

    /// <summary>The area's height</summary>
    public int Height { get; init; }

    /// <summary>The startup info's font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>The color of each line's name ("Video:")</summary>
    public string LabelColor { get; init; } = "TEXTCOLOR";

    /// <summary>The color of each line's value</summary>
    public string Color { get; init; } = "HIGHLIGHT";

    /// <summary>The color of the warnings</summary>
    public string WarningColor { get; init; } = "READHCOLOR";

    /// <summary>The area's own color on the pic, which the text is drawn over</summary>
    public string Background { get; init; } = "BKGDCOLOR";
}

public record DefaultMapInfo
{
    // Wolf3D's, for a game-info that doesn't say (a new stand-alone game's)

    /// <summary>#RRGGBB below the horizon, where no floor flat or floor sky is drawn</summary>
    public string FloorColor { get; init; } = "#717171";

    /// <summary>#RRGGBB above the horizon, where no ceiling flat or sky is drawn</summary>
    public string CeilingColor { get; init; } = "#383838";

    /// <summary>
    /// The story walls with no block of their own (plane 3) run up to, from story 1: how many 64
    /// unit stories tall they are
    /// </summary>
    public int WallHeight { get; init; } = 1;

    /// <summary>
    /// The player's story (1-8). A tile's block (plane 3: start and stop stories) that takes it in
    /// is a wall; one that ends below it is floor, stood on or looked down onto; one that starts
    /// above it is overhead.
    /// </summary>
    public int Story { get; init; } = 1;

    /// <summary>
    /// Which of a pushwall's stories move when it's pushed, for an A_PushWall or A_MoveWall that
    /// doesn't say: all (the whole column), above (the player's story and up; what's below stays
    /// as floor) or story (only the player's story; what's below and above stay)
    /// </summary>
    public string PushwallStories { get; init; } = "all";

    /// <summary>
    /// What a message's {floor-text} says, for a map without its own floor-text (Blake Stone's
    /// barrier switches' "ON FLOOR {floor}"); null for nothing
    /// </summary>
    public string? FloorText { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn in place of the ceiling color; null for none
    /// </summary>
    public string? Sky { get; init; } = null;

    /// <summary>A star sky above the horizon in place of a sky picture (and behind clouds); null for none</summary>
    public StarSkyInfo? StarSky { get; init; } = null;

    /// <summary>Clouds drifting over the sky (or the ceiling color); null for none</summary>
    public CloudSkyInfo? CloudSky { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn below the horizon in place of the floor color, showing
    /// where no floor flat is drawn (Midnight Assault's floor parallax); null for none
    /// </summary>
    public string? FloorSky { get; init; } = null;

    /// <summary>The floor sky drawn upside down, a reflection of a sky in water</summary>
    public bool FloorSkyMirror { get; init; }

    /// <summary>
    /// Texture on every floor tile the flat plane doesn't give one (see mapdefs flats); null
    /// leaves them the floor color
    /// </summary>
    public string? DefaultFloor { get; init; } = null;

    /// <summary>
    /// Texture on every ceiling tile the flat plane doesn't give one; null leaves them the
    /// ceiling color (or the sky). A sky is behind ceiling flats, so this covers it but for see-through pixels.
    /// </summary>
    public string? DefaultCeiling { get; init; } = null;

    /// <summary>
    /// Rain or snow falling on every level: a name in weather-types (or a built-in one: rain,
    /// heavy-rain, snow, blizzard); null or none for clear weather
    /// </summary>
    public string? Weather { get; init; } = null;

    /// <summary>
    /// Distance shading (night, fog) on every level; null leaves levels unshaded
    /// </summary>
    public ShadingInfo? Shading { get; init; } = null;

    /// <summary>
    /// Light zones every level has, by zone id (the zone plane's value); a map's own zones
    /// override these value by value
    /// </summary>
    public Dictionary<int, ZoneInfo> Zones { get; init; } = [];

    /// <summary>
    /// The reverb every level starts with, until the player steps into a zone with a reverb of its
    /// own (Gameplay/ZoneReverb.cs): one of Creative's presets by name (cave, sewer-pipe,
    /// stone-corridor...; the sound reference lists them), or none for dry (the default)
    /// </summary>
    public string? Reverb { get; init; }

    /// <summary>Tics (70 a second) a change of reverb crossfades over (default 35)</summary>
    public int? ReverbFade { get; init; }
}

/// <summary>A line of game-info level-start-text: its text (a $language key or the text; %m the level's name), font and color</summary>
public record LevelStartLine
{
    /// <summary>The text, or a $language key; %m in it is the level's name</summary>
    public string Text { get; init; } = "";

    /// <summary>Its font</summary>
    public string Font { get; init; } = "SmallFont";

    /// <summary>A color name from colors.yaml, #RRGGBB or a palette index</summary>
    public string Color { get; init; } = "White";

    /// <summary>How far down it is, in 320x200 pixels; left out, under the line before (the first 2 down)</summary>
    public int? Y { get; init; }
}

/// <summary>
/// A night sky of stars, drawn above the horizon in place of a sky picture (Wolf4SDL's
/// wl_atmos DrawStarSky, End of Destiny's sky levels): stars all around, nearer ones brighter,
/// turning with the view, on black; and a moon in one direction
/// </summary>
public record StarSkyInfo
{
    /// <summary>How many stars</summary>
    public int Stars { get; init; } = 500;

    /// <summary>The brightest star's palette index; fainter ones are the next 15 (Wolf3D's white to dark grey)</summary>
    public int Color { get; init; } = 15;

    /// <summary>The moon, in the direction of moon-angle (degrees, 0 east, counterclockwise); false for none</summary>
    public bool Moon { get; init; } = true;

    /// <summary>The moon's direction, in degrees: 0 east, counterclockwise</summary>
    public double MoonAngle { get; init; } = 45;

    /// <summary>What's behind the stars: a color name, #RRGGBB or palette index</summary>
    public string Background { get; init; } = "0";
}

/// <summary>
/// Clouds drifting high over the level (Wolf4SDL's wl_cloudsky, End of Destiny's sky levels):
/// a cloud picture made from a seed, as wl_cloudsky makes it, on a plane four stories above the
/// eye, moving the way angle says at speed. Drawn over a star sky (or the ceiling color), which
/// shows through where its colors say none.
/// </summary>
public record CloudSkyInfo
{
    /// <summary>The cloud picture's seed (wl_cloudsky's: any number makes its own clouds)</summary>
    public uint Seed { get; init; } = 626;

    /// <summary>How fast they move, in global units a tic (65536 a tile)</summary>
    public int Speed { get; init; } = 100;

    /// <summary>Which way they move, in degrees</summary>
    public int Angle { get; init; } = 200;

    /// <summary>
    /// Palette indices the cloud picture's values map to, darkest cloud first in wl_cloudsky's
    /// order; "none" leaves that much of it see-through. End of Destiny's: 31, 30, 29, 28, then
    /// three see-through.
    /// </summary>
    public List<string> Colors { get; init; } = ["31", "30", "29", "28", "none", "none", "none"];
}

/// <summary>
/// Rain or snow: particles falling all around the view, but not under a ceiling flat or an
/// arch, nor inside walls. Speeds are in texels a tic (64 a story, 70 tics a second).
/// </summary>
public record WeatherInfo
{
    /// <summary>The kinds every game has, which game-info weather-types can add to or replace</summary>
    public static IReadOnlyDictionary<string, WeatherInfo> BuiltIn { get; } = new Dictionary<string, WeatherInfo>(StringComparer.OrdinalIgnoreCase)
    {
        ["rain"] = new() { Kind = "rain", Count = 500, FallSpeed = 7, Length = 12, Color = "#A0A8B8" },
        ["heavy-rain"] = new() { Kind = "rain", Count = 1500, FallSpeed = 9, WindX = 1.5, Gust = 0.6, Length = 20, Color = "#A8B0C0" },
        ["snow"] = new() { Kind = "snow", Count = 800, FallSpeed = 0.7, Size = 1.5, Drift = 6, Color = "#E8E8F0" },
        ["blizzard"] = new() { Kind = "snow", Count = 4000, FallSpeed = 1.4, WindX = 5, WindY = 1.5, Gust = 0.7, GustTics = 200, Size = 1.5, Drift = 4,
            Color = "#F0F0F8", Distance = 6 },
    };

    /// <summary>What "none" is called: no weather, in place of the default map's</summary>
    public const string None = "none";

    /// <summary>The kinds a game's levels can name: the built-in ones, with its game-info's weather-types over them</summary>
    public static Dictionary<string, WeatherInfo> TypesOf(GameInfoAsset? gameInfo)
    {
        var types = new Dictionary<string, WeatherInfo>(BuiltIn, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, info) in gameInfo?.WeatherTypes ?? [])
            types[name] = info;
        return types;
    }

    /// <summary>rain (streaks) or snow (flakes)</summary>
    public string Kind { get; init; } = "rain";

    /// <summary>How many particles fall in the box around the view (2 x distance tiles across)</summary>
    public int Count { get; init; } = 600;

    /// <summary>How fast they fall</summary>
    public double FallSpeed { get; init; } = 6;

    /// <summary>How fast the wind carries them east (negative: west)</summary>
    public double WindX { get; init; }

    /// <summary>How fast the wind carries them south (negative: north)</summary>
    public double WindY { get; init; }

    /// <summary>How much the wind rises and falls, as a share of it: 0 steady, 1 from still to twice as strong</summary>
    public double Gust { get; init; }

    /// <summary>How long a gust takes to come and go, in tics</summary>
    public int GustTics { get; init; } = 280;

    /// <summary>Rain only: whether drops splash where they land on open floor</summary>
    public bool Splashes { get; init; } = true;

    /// <summary>Rain only: how long a streak is, in texels</summary>
    public double Length { get; init; } = 12;

    /// <summary>Snow only: how big a flake is, in texels</summary>
    public double Size { get; init; } = 1.5;

    /// <summary>Snow only: how far a flake sways from side to side, in texels</summary>
    public double Drift { get; init; }

    /// <summary>A color name, #RRGGBB or palette index; dimmed with distance</summary>
    public string Color { get; init; } = "#B0B8C8";

    /// <summary>How far away, in tiles, they're drawn</summary>
    public int Distance { get; init; } = 8;

    /// <summary>
    /// The amount falling changes as the level's played (End of Destiny's variable weather): it
    /// starts with none (40 in 100), some (20 in 100) or all of count (40 in 100); every
    /// vary-every seconds there's a vary-chance it starts to thicken or thin (whichever it can,
    /// else either), by vary-rate of count a second, until it's all or none
    /// </summary>
    public bool Vary { get; init; }

    /// <summary>Seconds between the chances for the amount to start changing</summary>
    public double VaryEvery { get; init; } = 20;

    /// <summary>The chance each time, 0 to 1</summary>
    public double VaryChance { get; init; } = 0.2;

    /// <summary>How fast it changes, as a share of count a second</summary>
    public double VaryRate { get; init; } = 0.02;
}

/// <summary>
/// How the tiles of a light zone (those with its id on the zone plane, plane 5; 0 is no zone,
/// the level's light) are lit, in place of the level's light. Walls take the light of the tile
/// they're seen from, floors and ceilings their own tile's, sprites the tile they're on.
/// Distance still fades them as the level's shading says. Switches and actor states change
/// zones as the level is played (A_SetZoneLight, A_ToggleZoneLight, A_SetZoneEffect), and saved
/// games keep the changes.
/// </summary>
public record ZoneInfo
{
    /// <summary>Light, 0 (black) to 255 (full, the default)</summary>
    public int? Light { get; init; }

    /// <summary>#RRGGBB the light is tinted with (default white: no tint), e.g. "#FF4040" for red emergency lighting</summary>
    public string? Color { get; init; }

    /// <summary>
    /// How the light moves by itself: none (the default), flicker (jumps between low and the
    /// light at random, up to tics apart), pulse (glows down to low and back every tics) or
    /// strobe (the light for bright-tics, then low, every tics)
    /// </summary>
    public string? Effect { get; init; }

    /// <summary>The effect's dark end, 0 to 255 (default half the light)</summary>
    public int? Low { get; init; }

    /// <summary>The effect's timing, 70 a second (default flicker 8, pulse 70, strobe 35)</summary>
    public int? Tics { get; init; }

    /// <summary>How long a strobe stays at the light each time (default 5)</summary>
    public int? BrightTics { get; init; }

    /// <summary>
    /// A sound (sound-seq name) looped, unplaced, while the player is in the zone: rain, crickets,
    /// a train (Gameplay/ZoneAmbience.cs). "none" is silence; a zone without one leaves whatever's
    /// playing as it is.
    /// </summary>
    public string? Ambient { get; init; }

    /// <summary>Played in place of ambient while the player's in disguise</summary>
    public string? AmbientDisguised { get; init; }

    /// <summary>
    /// Played in place of ambient while no enemy has noticed the player yet on the level
    /// (Gameplay/Stealth.cs: Midnight Assault's piano bar, its stealthActive); in disguise,
    /// ambient-disguised comes first
    /// </summary>
    public string? AmbientUndetected { get; init; }

    /// <summary>
    /// Tics (70 a second) the ambient sound takes to fade over as the player steps into the
    /// zone, the last zone's sound fading out as this one's fades in (default 0: at once). It's
    /// the zone stepped into that says
    /// </summary>
    public int? AmbientFade { get; init; }

    /// <summary>
    /// A second sound looped over ambient (rain on the roof over the wind), fading as ambient-fade
    /// says. A zone with any ambient sound sets both loops: without an ambient-2, the second stops
    /// as the player steps in. "none" is silence
    /// </summary>
    [YamlDotNet.Serialization.YamlMember(Alias = "ambient-2")]
    public string? Ambient2 { get; init; }

    /// <summary>Played in place of ambient-2 while the player's in disguise</summary>
    [YamlDotNet.Serialization.YamlMember(Alias = "ambient-2-disguised")]
    public string? Ambient2Disguised { get; init; }

    /// <summary>Played in place of ambient-2 while no enemy has noticed the player yet on the level</summary>
    [YamlDotNet.Serialization.YamlMember(Alias = "ambient-2-undetected")]
    public string? Ambient2Undetected { get; init; }

    /// <summary>
    /// The reverb the player hears in the zone, as they step in (Gameplay/ZoneReverb.cs): a preset's
    /// name (cave, sewer-pipe, hallway...), or none for dry. A zone without one leaves the reverb as
    /// it is, so a doorway between two rooms doesn't flicker
    /// </summary>
    public string? Reverb { get; init; }

    /// <summary>Tics the reverb takes to crossfade as the player steps in; the map's reverb-fade when left out</summary>
    public int? ReverbFade { get; init; }

    /// <summary>
    /// Whether it says anything about light. A zone with only ambient sound isn't a light zone:
    /// its tiles keep the level's light.
    /// </summary>
    public bool HasLight => Light != null || Color != null || Effect != null || Low != null || Tics != null || BrightTics != null;
}

/// <summary>
/// How the textures of the tiles with its tag (the tag plane, plane 4) slide along, as Midnight
/// Assault's scrolling walls and flats: conveyor belts, waterfalls, moving water. Speeds are in
/// texels a tic (64 a tile, 70 tics a second; Midnight Assault's fast was 2, its medium 0.333);
/// negative goes the other way. Set per map only (maps: NAME: scrollers:). Switches and actor
/// states start, stop and re-speed it (A_StartScroll, A_StopScroll, A_ToggleScroll, A_SetScroll),
/// and saved games keep the changes.
/// </summary>
public record ScrollerInfo
{
    /// <summary>On a wall face, to the right as you look at it; on a floor or ceiling, east</summary>
    public double X { get; init; }

    /// <summary>On a wall face, down; on a floor or ceiling, south</summary>
    public double Y { get; init; }

    /// <summary>Whether the faces of tagged walls scroll (not door jambs, doors, lintels, arch undersides or wall patches)</summary>
    public bool Walls { get; init; } = true;

    /// <summary>Whether the floor flats of tagged tiles scroll</summary>
    public bool Floor { get; init; } = true;

    /// <summary>Whether the ceiling flats of tagged tiles scroll</summary>
    public bool Ceiling { get; init; } = true;

    /// <summary>Whether it's scrolling as the level starts; false waits for a switch</summary>
    public bool Active { get; init; } = true;
}

/// <summary>
/// How a level is shaded: everything is dimmed to its light, then fades toward the fade color
/// with distance. Each value left out comes from the default map's shading, else the default
/// here. A level with neither map nor default map shading isn't shaded. The sky is never shaded,
/// and a frame with the bright modifier (or an actor with the bright flag) is drawn at full light.
/// </summary>
public record ShadingInfo
{
    /// <summary>#RRGGBB distance fades toward: black for night, grey for fog (default black)</summary>
    public string? FadeColor { get; init; }

    /// <summary>Tiles away, along the view, the fade starts (default 0)</summary>
    public double? FadeStart { get; init; }

    /// <summary>Tiles away the fade reaches max-fade (default 16)</summary>
    public double? FadeEnd { get; init; }

    /// <summary>How far toward the fade color, in percent, the view fades at fade-end and beyond (default 100)</summary>
    public int? MaxFade { get; init; }

    /// <summary>Light everywhere, 0 (black) to 255 (full, the default)</summary>
    public int? Light { get; init; }

    /// <summary>
    /// How the fade grows past fade-start: linear (the default), reaching max-fade at fade-end;
    /// or inverse, as Blake Stone's, max-fade × (1 − fade-start / distance), nearing max-fade
    /// far away (fade-end isn't used)
    /// </summary>
    public string? FadeCurve { get; init; }
}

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
}

/// <summary>
/// game-info `article`: the page every article is laid out on (320x200). The screen is filled
/// with background, then the frame's pictures are drawn in order, then the text goes between the
/// margins, in lines of 10 pixels, and the page number last. Each value left out is Wolf3D's.
/// </summary>
public record ArticleInfo
{
    public const int ScreenWidth = 320, ScreenHeight = 200, FontHeight = 10;

    /// <summary>The color the screen is filled with first (a colors.yaml name)</summary>
    public string Background { get; init; } = "BACKCOLOR";

    /// <summary>Pictures drawn on every page, before the text: Wolf3D's help window by default, or one full-screen picture</summary>
    public List<PicPlacement> Frame { get; init; } =
    [
        new() { Pic = "h_topwindow", X = 0, Y = 0 },
        new() { Pic = "h_leftwindow", X = 0, Y = 8 },
        new() { Pic = "h_rightwindow", X = 312, Y = 8 },
        new() { Pic = "h_bottominfo", X = 8, Y = 176 },
    ];

    /// <summary>Pixels kept clear of text at each edge</summary>
    public ArticleMargins Margins { get; init; } = new();

    /// <summary>The text's color until a ^C changes it (a colors.yaml name)</summary>
    public string TextColor { get; init; } = "Black";

    /// <summary>"pg 1 of 2": where, in what color, and how it's written ({0} the page, {1} how many)</summary>
    public ArticlePageNumber PageNumber { get; init; } = new();

    /// <summary>The lines of text a page has between its margins</summary>
    public int TextRows => Math.Max((ScreenHeight - Margins.Top - Margins.Bottom) / FontHeight, 1);
}

public record ArticleMargins
{
    /// <summary>Pixels clear above the text</summary>
    public int Top { get; init; } = 16;

    /// <summary>Pixels clear below the text</summary>
    public int Bottom { get; init; } = 32;

    /// <summary>Pixels clear left of the text</summary>
    public int Left { get; init; } = 16;

    /// <summary>Pixels clear right of the text</summary>
    public int Right { get; init; } = 16;
}

public record ArticlePageNumber
{
    /// <summary>false leaves it out</summary>
    public bool Show { get; init; } = true;

    /// <summary>Where it starts across, in 320x200 pixels</summary>
    public int X { get; init; } = 213;

    /// <summary>Where it starts down, in 320x200 pixels</summary>
    public int Y { get; init; } = 183;

    /// <summary>Its color (a colors.yaml name)</summary>
    public string Color { get; init; } = "Dark Yellow";

    /// <summary>How it's written: {0} is the page, {1} how many there are</summary>
    public string Format { get; init; } = "pg {0} of {1}";

    public string Text(int page, int pages) => Format.Replace("{0}", page.ToString()).Replace("{1}", pages.ToString());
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

/// <summary>
/// A map's `loadout:` (Gameplay/MapLoadouts.cs), applied in this order: the weapons taken, the
/// items given, then the health set and capped
/// </summary>
public record MapLoadout
{
    /// <summary>
    /// Every weapon taken, with the ammo the weapons fire (but not what's loaded in a weapon's
    /// magazine, which waits for the weapon to be picked up again, nor an Ammo item no weapon
    /// fires, as Midnight Assault's medkits: the original's RemoveAllWeapons)
    /// </summary>
    public bool TakeWeapons { get; init; }

    /// <summary>Items given (class: amount), weapons included</summary>
    public Dictionary<string, int> Give { get; init; } = new();

    /// <summary>The player's health set to this (P.O.W.'s 1); null leaves it</summary>
    public int? Health { get; init; }

    /// <summary>The player's health brought down to this if it's more (Hidden Tunnels' 50); null for no cap</summary>
    public int? HealthCap { get; init; }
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

public record MapInfo
{
    /// <summary>
    /// Name shown for the level (e.g. on saves), or a $language key; when unset it's
    /// "Episode X, Floor Y" (just "Floor Y" in a single-episode game)
    /// </summary>
    public string? Name { get; init; }

    /// <summary>"select-name": the level's row on an episode's level select menu; its name when unset</summary>
    public string? SelectName { get; init; }

    /// <summary>
    /// "starts-locked": on an episode's level select menu, the level is greyed out and can't be
    /// picked until its name is unlocked (A_Unlock, Lua game.unlock or the unlock command)
    /// </summary>
    public bool StartsLocked { get; init; }

    /// <summary>"locked-name": the level's row while it's locked (text or $LANGUAGE key)</summary>
    public string? LockedName { get; init; }

    /// <summary>
    /// Who made the level (or a $language key), for crediting a map pack's authors: the
    /// level-end screen shows it where intermission.yaml has an author value. Optional.
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// A deathmatch arena: picked by name in the multiplayer lobby. It's in no episode, so it's
    /// only played alone by warping to it (the map command), to try it out
    /// </summary>
    public bool Deathmatch { get; init; }

    /// <summary>
    /// The multiplayer modes the map is an arena for, by id (deathmatch, team-deathmatch, ctf,
    /// heist, domination, king-of-the-hill, horde, prop-hunt). Left out, a `deathmatch: true`
    /// arena is one for every mode but heist, which needs treasure placed for it: the others find
    /// their flags, points and spawns on any map when it has none placed.
    /// </summary>
    public List<string> Modes { get; init; } = [];

    /// <summary>
    /// The map's own Horde waves, in place of the game's (game-info's top-level `horde`) while a
    /// Horde game is played on it: a map pack's arena can send its own enemies without changing
    /// Horde on every other map. Left out, the map has the game's.
    /// </summary>
    public HordeInfo? Horde { get; init; }

    /// <summary>Whether the map is an arena for a multiplayer mode (its id)</summary>
    public bool IsArenaFor(string mode) =>
        Modes.Count > 0
            ? Modes.Contains(mode, StringComparer.OrdinalIgnoreCase)
            : Deathmatch && mode is "deathmatch" or "team-deathmatch" or "ctf" or "domination" or "king-of-the-hill" or "horde" or "prop-hunt";

    //public string Current { get; set; }

    /// <summary>
    /// The level the exit leads to. Left out, leaving this level wins its cluster (a boss floor),
    /// as the victory tile does, unless it ends the game (end-message, ends-game).
    /// </summary>
    public string Next { get; init; } = null!;

    /// <summary>The level the secret exit leads to; left out, the secret exit goes to next</summary>
    public string? SecretNext { get; init; } = null;

    /// <summary>
    /// The entrance the next level (or the secret one) is entered by: its mapdefs player start
    /// with that entrance, and its entrance-briefings' briefing (Midnight Assault's Laboratories
    /// leading into Base by its other way in). On a hub level kept as it was left, the player
    /// comes out at that start (back from one of the hub's levels, by its way in). Null: the
    /// level's own start (on a kept hub level, where the player left it).
    /// </summary>
    public string? NextEntrance { get; init; } = null;

    /// <summary>The entrance secret-next is entered by, as next-entrance is for next</summary>
    public string? SecretNextEntrance { get; init; } = null;

    /// <summary>The briefing shown in place of <see cref="Briefing"/> when the level is entered by an entrance, by its name</summary>
    public Dictionary<string, string> EntranceBriefings { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Text (or a $language key) that makes leaving this level end the game, as the Spear of
    /// Destiny demo's last floor does: the intermission, then this message, then the high scores.
    /// The game isn't won, so there's no victory.
    /// </summary>
    public string? EndMessage { get; init; } = null;

    /// <summary>
    /// Leaving this level ends the game, though it isn't won: its intermission and debriefing,
    /// then the high scores, with no victory (Midnight Assault's Dog Tag, Challenge and
    /// Completionist missions, each a game of its own). An end-message does too.
    /// </summary>
    public bool EndsGame { get; init; }

    /// <summary>
    /// An article (a text, in Wolf3D's help text format: ^P pages, ^C colors, ^G pictures) shown
    /// before the level, as Midnight Assault's mission briefings were: when it's entered afresh,
    /// not when it's loaded, returned to or restarted after dying, nor in a demo or a game with
    /// others
    /// </summary>
    public string? Briefing { get; init; } = null;

    /// <summary>An article shown once the level's won: after its level-end screen, or before the victory tally of a cluster it ends</summary>
    public string? Debriefing { get; init; } = null;

    /// <summary>
    /// The pictures the level-end screen's BJ (intermission.yaml bj) breathes through for this
    /// level, in place of his own, at his place and pace: Midnight Assault's three photos of each
    /// level (LevelPhotoAnimate)
    /// </summary>
    public List<string> IntermissionPics { get; init; } = [];

    /// <summary>
    /// "bonus-screen": the level's end screen is intermission.yaml's bonus-screen (a flat bonus,
    /// no tally) in place of the tally, when the pack has one: Wolf3D's secret floors, Spear's
    /// boss floors and secret areas
    /// </summary>
    public bool BonusScreen { get; init; }

    /// <summary>
    /// "bonus-screen-labels": the bonus screen's text on this level, in place of its own labels
    /// (Spear's "trans grosse defeated!", "secret tunnel area completed!")
    /// </summary>
    public List<IntermissionLabel> BonusScreenLabels { get; init; } = [];

    /// <summary>
    /// The level's floor number: the status bar and level-end screen show it, a level with no
    /// name is called "Episode X, Floor Y" (or "Floor Y") by it, and elevators find a cluster's
    /// floors by it. 0 or less: a level with no name is called by its map name.
    /// </summary>
    public int FloorNumber { get; init; }

    /// <summary>
    /// The status bar's level text in place of its prefix and number (Blake Stone's "SECRET 1"
    /// on a secret floor); the floor number when unset
    /// </summary>
    public string? LevelLabel { get; init; }

    /// <summary>
    /// What a message's {floor-text} says on this level, in place of default-map's (a $language
    /// key or the text, with {floor} its floor number): Blake Stone's "ON SECRET FLOOR 1"
    /// </summary>
    public string? FloorText { get; init; }

    /// <summary>The par time in seconds, shown on the level-end screen; finishing sooner earns a time bonus</summary>
    public int ParTime { get; init; } = 0;

    /// <summary>The music the level plays</summary>
    public string Music { get; init; } = null!;

    /// <summary>
    /// The cluster (a clusters key) the level is in: its levels' tallies are added up and its
    /// ending shown when it's won, and it's the episode number in the level's name when it has none
    /// </summary>
    public short Cluster { get; init; }

    /// <summary>#RRGGBB below the horizon, where no floor flat or floor sky is drawn; left out, default-map's</summary>
    public string? FloorColor { get; init; } = null;

    /// <summary>#RRGGBB above the horizon, where no ceiling flat or sky is drawn; left out, default-map's</summary>
    public string? CeilingColor { get; init; } = null;

    /// <summary>
    /// The second pair of colors, swapped with the first by A_Warp's "swapcolors" (End of
    /// Destiny's teleporters, levelinfo floor2/ceiling2): each warp swaps them back and forth.
    /// Left out, the swap keeps the first one.
    /// </summary>
    public string? AltFloorColor { get; init; } = null;

    /// <summary>The second ceiling color, swapped in with alt-floor-color by A_Warp's "swapcolors"</summary>
    public string? AltCeilingColor { get; init; } = null;

    /// <summary>
    /// How many 64 unit stories tall the walls are; null uses the default map's
    /// </summary>
    public int? WallHeight { get; init; } = null;

    /// <summary>The player's story (1-8); null uses the default map's</summary>
    public int? Story { get; init; } = null;

    /// <summary>Which of a pushwall's stories move (all, above or story); null uses the default map's</summary>
    public string? PushwallStories { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn in place of the ceiling color; null uses the default map's
    /// </summary>
    public string? Sky { get; init; } = null;

    /// <summary>A star sky above the horizon in place of a sky picture (and behind clouds); null for none</summary>
    public StarSkyInfo? StarSky { get; init; } = null;

    /// <summary>Clouds drifting over the sky (or the ceiling color); null for none</summary>
    public CloudSkyInfo? CloudSky { get; init; } = null;

    /// <summary>
    /// Graphic (or wall texture) drawn below the horizon in place of the floor color, showing
    /// where no floor flat is drawn: the land below a bridge, water under the shore (Midnight
    /// Assault's floor parallax). It runs down from the horizon, turning with the view as the sky
    /// does; with floor-sky-mirror it's drawn upside down from the horizon, a reflection. Null
    /// uses the default map's ("none" for none).
    /// </summary>
    public string? FloorSky { get; init; } = null;

    /// <summary>The floor sky drawn upside down from the horizon (a sky reflected in water)</summary>
    public bool FloorSkyMirror { get; init; }

    /// <summary>
    /// Texture for floor tiles the flat plane doesn't give one; null uses the default map's
    /// </summary>
    public string? DefaultFloor { get; init; } = null;

    /// <summary>
    /// Texture for ceiling tiles the flat plane doesn't give one; null uses the default map's
    /// </summary>
    public string? DefaultCeiling { get; init; } = null;

    /// <summary>
    /// Rain or snow (a weather-types name); null uses the default map's, none for clear weather
    /// </summary>
    public string? Weather { get; init; } = null;

    /// <summary>
    /// The view rumbles through the level, as Midnight Assault's train chase did: a quake of up to
    /// this power (0-200; the original's was 10) every 20 to 140 tics. 0 (the default) for none.
    /// </summary>
    public int Shake { get; init; }

    /// <summary>
    /// The level has to be got through unseen (Midnight Assault's Stealth Challenge): the first
    /// enemy to notice the player ends it, as a death, with game-info stealth's caught message
    /// </summary>
    public bool StealthOnly { get; init; }

    /// <summary>
    /// Seconds the level gives the player (Midnight Assault's Timed Challenge: 600), counted on
    /// the level's own clock, so it starts again with the level (after a death too) and a saved
    /// game keeps what's left. When it's up the player dies. statusbar.yaml's level-timer shows
    /// what's left. 0 (the default) for no limit.
    /// </summary>
    public int TimeLimit { get; init; }

    /// <summary>
    /// With a time-limit: the time running out, or the player dying before it does, completes the
    /// level instead (End of Destiny's timed levels): they go on to the next with their health
    /// back to full and no life lost
    /// </summary>
    public bool TimeLimitCompletes { get; init; }

    /// <summary>
    /// The status bar's radar shows on this map, where statusbar.yaml's radar is maps-only
    /// (Midnight Assault's Stealth Challenge, whose map of what's been seen stays on screen)
    /// </summary>
    public bool Radar { get; init; }

    /// <summary>
    /// What the player has as the level starts afresh (a new game, the level before, a death),
    /// not a saved game loaded: Midnight Assault's SetupMapSpecialFeatures. Null: what they had.
    /// </summary>
    public MapLoadout? Loadout { get; init; }

    /// <summary>
    /// Distance shading; each value left out uses the default map's
    /// </summary>
    public ShadingInfo? Shading { get; init; } = null;

    /// <summary>
    /// Light zones by zone id; each value left out uses the default map's zone of that id
    /// </summary>
    public Dictionary<int, ZoneInfo>? Zones { get; init; } = null;

    /// <summary>
    /// The reverb the level starts with, until the player steps into a zone with one of its own
    /// (a preset's name, or none for dry); the default map's when left out
    /// </summary>
    public string? Reverb { get; init; }

    /// <summary>Tics a change of reverb crossfades over; the default map's when left out (35)</summary>
    public int? ReverbFade { get; init; }

    /// <summary>Scrolling walls and flats by tag (the tag plane's value)</summary>
    public Dictionary<int, ScrollerInfo>? Scrollers { get; init; } = null;
}