namespace PFWolf.Assets;

// game-info's settings grouped by what they're about (fades:, death:, menu:...). Up to 0.9.5
// each was a key of its own at the root (death-fade-style, menu-cursor...), which is still read:
// GameInfoFormerKeys writes those the grouped way as the file is read.

/// <summary>
/// One fade: its style, length and color. Every style is palette, fizzle, melt, mosaic,
/// crossfade, dither, burn, iris, doors, crt, clock, spiral, wipe-left, wipe-right, wipe-up,
/// wipe-down or blinds (see FadeStyle); tics are 70 a second, and a palette fade takes a step every
/// 2 tics or so. Iris, doors and crt shut on the color a fade goes to and open from it; between two
/// pictures (a level's first view) they shut to black and open.
/// </summary>
public record FadeInfo
{
    /// <summary>How it fades</summary>
    public string? Style { get; init; }

    /// <summary>Its length in tics (70 a second)</summary>
    public int? Tics { get; init; }

    /// <summary>The color it fades to: a color name, #RRGGBB or palette index (menu and death only)</summary>
    public string? Color { get; init; }
}

/// <summary>How the screen fades, by when</summary>
public record FadesInfo
{
    /// <summary>
    /// Between screens: style (default palette) and tics, the length of every screen fade when
    /// set (otherwise each keeps its own, mostly 60). Was screen-fade-style and screen-fade-tics.
    /// </summary>
    public FadeInfo Screen { get; init; } = new();

    /// <summary>
    /// Leaving and coming back to the control panel: style (default the screen's), tics (default
    /// 20) and color, #RRGGBB the screen fades to when leaving it. Was menu-fade-style, -tics, -color.
    /// </summary>
    public FadeInfo Menu { get; init; } = new();

    /// <summary>
    /// How the view appears when a level starts, or restarts after dying: style (default fizzle)
    /// and tics (default 20). Was level-fade-style and level-fade-tics.
    /// </summary>
    public FadeInfo Level { get; init; } = new();

    /// <summary>
    /// How the view changes over when the player dies, and to the death cam after a boss dies:
    /// style (default fizzle; palette has nothing to fade here, so it cuts straight over), tics
    /// (default 70) and color (default Maroon). Was death-fade-style, -tics, -color.
    /// </summary>
    public FadeInfo Death { get; init; } = new();
}

/// <summary>What happens when the player dies</summary>
public record DeathInfo
{
    /// <summary>How fast the dead player turns to face their killer, in degrees a tic (default 2). Was death-turn-speed.</summary>
    public int? TurnSpeed { get; init; }

    /// <summary>
    /// How high the dead player's view drops to, as Doom's does, while they turn to face their
    /// killer: in texels above the floor (64 a story, 32 standing; 4-60). Left out, the view
    /// stays where it is, as in Wolf3D. Was death-drop-height.
    /// </summary>
    public int? DropHeight { get; init; }

    /// <summary>How fast the dead player's view drops, in texels a tic (default 1). Was death-drop-speed.</summary>
    public int? DropSpeed { get; init; }

    /// <summary>
    /// How long the death fade's color stays up before the level restarts or the game ends,
    /// in tics, unless a key is pressed (default 100). Was death-hold-tics.
    /// </summary>
    public int? HoldTics { get; init; }

    /// <summary>
    /// Dying puts the player back as they came into the level (health, score, items), less a
    /// life, as Blake Stone does; otherwise they restart with the starting health and items.
    /// Was death-restores-level-start.
    /// </summary>
    public bool RestoresLevelStart { get; init; }

    /// <summary>
    /// Items a death gives back as the player had them coming into the level, after the
    /// starting items (Midnight Assault's medkits: oldmedkits). Not with restores-level-start,
    /// which puts everything back. Was death-keeps.
    /// </summary>
    public List<string> Keeps { get; init; } = [];

    /// <summary>
    /// Asked after a death with lives left, once the player has quick-saved or quick-loaded in
    /// this game: yes loads the quicksave (Blake Stone's "Auto Quick Load?", bstone's pickquick);
    /// never asked when unset. Was quick-load-after-death.
    /// </summary>
    public string? QuickLoad { get; init; }
}

/// <summary>How the menus (the control panel) look</summary>
public record MenuInfo
{
    /// <summary>
    /// The gun cursor (c_cursor1/c_cursor2): "none" leaves it out, the chosen item shown by its
    /// color alone (End of Destiny's HIDEMENUSTUFF). Left out, the gun. Was menu-cursor.
    /// </summary>
    public string? Cursor { get; init; }

    /// <summary>Graphic drawn behind the menus in place of their background color, when set. Was menu-backdrop.</summary>
    public string? Backdrop { get; init; }

    /// <summary>The band across the top of the menus and high scores; Wolf3D's when unset. Was menu-stripe.</summary>
    public MenuStripeInfo Stripe { get; init; } = new();

    /// <summary>
    /// Secret screens on the main menu (Spear's I+D picture of id): when every one of an egg's
    /// keys is held as a menu choice is made, its screens are shown, then the main menu comes
    /// back to its own music. None by default. Was menu-easter-eggs.
    /// </summary>
    public List<MenuEasterEggInfo> EasterEggs { get; init; } = [];

    /// <summary>
    /// The box the menus' questions and messages are shown in (Blake Stone's bevelled one); the
    /// Wolf3D window when unset. Was menu-message.
    /// </summary>
    public MenuMessageInfo? Message { get; init; }
}

/// <summary>The music for the screens outside play</summary>
public record MusicInfo
{
    /// <summary>The title, demo loop and control panel's. Was intro-music.</summary>
    public string? Intro { get; init; }

    /// <summary>
    /// The control panel's, in place of what each menudef plays (a pack built on another pack's
    /// menus, with its own song); the menudefs' own when unset. Was menu-music.
    /// </summary>
    public string? Menu { get; init; }

    /// <summary>The high scores screen's. Was high-scores-music.</summary>
    public string? HighScores { get; init; }
}

/// <summary>What's shown as a level starts</summary>
public record LevelStartInfo
{
    /// <summary>
    /// A presenter script (presenter.yaml's message box) shown as a level loads, in place of the
    /// "get psyched" picture: Blake Stone's "Get Ready, Blake!". Was level-start-message.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Whether the message shows again when a level starts over after a death, the view then
    /// fading in (bstone's GameLoop: "Get Ready, Blake!" on every level load, deaths included).
    /// Off (Wolf3D's): a death's restart shows nothing and the view fizzles in.
    /// Was level-start-message-after-death.
    /// </summary>
    public bool MessageAfterDeath { get; init; }

    /// <summary>
    /// Lines of text over the "get psyched" screen, each centred, the first at the top (2 down)
    /// and each next one under it (End of Destiny's "Now entering" and the level's name). %m in a
    /// line is the level's name as the player sees it. None: the picture alone, as Wolf3D's.
    /// Was level-start-text.
    /// </summary>
    public List<LevelStartLine> Text { get; init; } = [];

    /// <summary>
    /// How long the "get psyched" screen holds, in tics (70 a second), unless a key's pressed:
    /// Wolf3D's 70 when unset (Midnight Assault's "Now entering..." held 3 seconds). Was level-start-tics.
    /// </summary>
    public int? Tics { get; init; }
}

/// <summary>How pushwalls move</summary>
public record PushwallsInfo
{
    /// <summary>
    /// How many tiles a pushwall slides, unless something stops it sooner (default 2, Wolf3D's;
    /// End of Destiny's go 3). Was pushwall-distance.
    /// </summary>
    public int? Distance { get; init; }

    /// <summary>
    /// How fast a pushwall slides, as a multiple of Wolf3D's tile per 128 tics (default 1; Blake
    /// Stone's go 4, a tile per 32 tics). 128 must divide by it for a whole number of tics a tile.
    /// Was pushwall-speed.
    /// </summary>
    public int? Speed { get; init; }

    /// <summary>
    /// A pushwall starting to move joins the areas (floor codes) in front of and behind it for good,
    /// and the players' areas are worked out again at once, so enemies in the room it opens onto see
    /// and hear them straight away -- Blake Stone's way (bstone's PushWall calls TransformAreas).
    /// Off (Wolf3D's way, which its demos play back by), the room beyond joins only when a player
    /// steps into it or a door opens or closes. Was pushwall-joins-areas.
    /// </summary>
    public bool JoinsAreas { get; init; }
}

/// <summary>How the game's demos are recorded and played</summary>
public record DemosInfo
{
    /// <summary>
    /// The skill (a key in skills) demos are recorded and played back on; the hardest (last)
    /// one when unset. A demo only replays right on the skill it was recorded on. Was demo-skill.
    /// </summary>
    public string? Skill { get; init; }

    /// <summary>
    /// How they're laid out: "id" (the default; 3 bytes a frame, each frame 4 tics) or "jam"
    /// (Blake Stone's: 4 bytes a frame, the fourth the frame's tics). Was demo-format.
    /// </summary>
    public string? Format { get; init; }
}

/// <summary>How blasts (A_Explode) treat the player and doors</summary>
public record BlastsInfo
{
    /// <summary>
    /// What a player standing in a blast (A_Explode "hurtplayer") takes, whatever the blast deals
    /// to anything else, before the skill's blast-damage-taken and damage-taken: Blake Stone's 20
    /// (bstone's ExplodeFill hurts Blake by EXPLODE_DAMAGE). A blast's playermax still caps it.
    /// 0 (the default): the blast's own damage. Was blast-player-damage.
    /// </summary>
    public int PlayerDamage { get; init; }

    /// <summary>
    /// A blast spreads through a door that's opening or closing, as through an open one; only a
    /// shut door stops it: Blake Stone's way (bstone's ExplodeFill takes any door that isn't fully
    /// closed as open). Off (the default), only an open door lets it through. On, a blast going
    /// off on a door's tile, open or not, does nothing, as one in a wall (bstone's ExplodeRadius
    /// gave up on any tile its tilemap held, doors' too), and it spreads as bstone's ExplodeFill:
    /// depth first (east, west, south, north), hurting on each tile the player standing there,
    /// else the one thing the tile holds. Was blasts-through-moving-doors.
    /// </summary>
    public bool ThroughMovingDoors { get; init; }

    /// <summary>
    /// A class spawned on each shootable thing a blast hurts, where it stands: Blake Stone's small
    /// burst (bstone's SpawnFlash, from ExplodeFill). None on a cloaked actor (Planet Strike's) or
    /// one with the actor property `blast.noflash` (bstone's floating bombs, transports and armed
    /// detonators, which its ExplodeFill deals with apart). Unset (the default): no flash.
    /// Was blast-flash.
    /// </summary>
    public string? Flash { get; init; }
}

/// <summary>
/// The ways a game plays that differ from Wolf3D's, each off (Wolf3D's way) unless set: most of
/// them Blake Stone's
/// </summary>
public record RulesInfo
{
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
    /// A player's missile (A_Missile) flies its frame's tics one at a time, and is stopped at the
    /// first step whose box (ProjSize either way) touches a wall or the tile a solid thing holds:
    /// a shootable one it hurts, any other it just bursts on. Blake Stone's way (bstone's
    /// ProjectileTryMove for the grenade and the anti-plasma cannon's shot), so a fast missile
    /// can't step over an enemy between frames. Off (the default), it moves the whole frame at
    /// once and hits what's within half a projectile's size of where it ends up.
    /// </summary>
    public bool MissilesStepEachTic { get; init; }

    /// <summary>
    /// A teleporter wall to another floor (A_Teleport, 0xF4nn) puts the player at that floor's own
    /// start, or where they were left on a floor they've been to -- Planet Strike's way, whose
    /// teleporters don't line up from floor to floor. Off (Aliens of Gold's, bstone's
    /// AlignPlayerOnTransporter), they come out on the same tile they left from.
    /// </summary>
    public bool TeleportToFloorStart { get; init; }

    /// <summary>
    /// A sound the player makes pressing use at a wall (any wall, a switch or panel too, but not a
    /// door), every tic it's held, unless it's still sounding from before: Blake Stone's thud
    /// (bstone's Cmd_Use and HITWALLSND). Unset (as Wolf3D), use at a wall makes no sound.
    /// </summary>
    public string? UseWallSound { get; init; }

    /// <summary>
    /// Which deaths of an enemy give the player its `points`, by what killed it: player (a
    /// player's shot, blow or missile), world (a trap, a blast no one owns, a cheat), enemies
    /// (another monster, the player's allies among them, or a barrel that was shot: they're
    /// monsters too) and self (it blew itself up: A_SelfDestruct). The default is [player, world,
    /// self], as Wolf3D and Blake Stone play; with enemies too, every death pays (End of Destiny).
    /// An empty list: no kill gives points. A class's `points.from` property is used in place of
    /// this. It's the score alone: the kill and points ratios count an enemy however it died.
    /// </summary>
    public List<string> PointsFrom { get; init; } = ["player", "world", "self"];

    /// <summary>
    /// How near the player's middle can get to a living enemy's, east-west and north-south, in texels
    /// (64 to a tile, the default: Wolf3D's MINACTORDIST). End of Destiny lets them within 54. Only
    /// the player's own walk: an enemy still stops a tile short of them. A class with a `radius`
    /// uses that instead.
    /// </summary>
    public int EnemySpace { get; init; } = 64;

    /// <summary>
    /// An enemy that has never been on screen does nothing while no open door joins its area to a
    /// player's, even when it's already after them (Wolf3D's way, the default). Off, one that's
    /// after them keeps coming when a door shuts between (End of Destiny).
    /// </summary>
    public bool ChasersSleep { get; init; } = true;

    /// <summary>
    /// An item is taken only as the player steps onto its tile: they're on it with the view point, a
    /// third of a tile behind them, still off it (End of Destiny). Off (Wolf3D's way, the default),
    /// it's taken from just outside its tile too, and by standing on it.
    /// </summary>
    public bool ItemsSteppedOn { get; init; }
}
