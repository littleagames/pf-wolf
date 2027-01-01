using Microsoft.Extensions.DependencyInjection;
using SDL2;
using System;
using PFWolf.Assets;
using PFWolf.Configuration;
using PFWolf.Constants;
using PFWolf.Extensions;
using PFWolf.Fonts;
using PFWolf.Loaders;
using PFWolf.Managers;

namespace PFWolf;

internal static partial class GameHost
{
    // The managers, all made in InitServices
    private static VideoManager _videoManager = null!;
    internal static AudioManager AudioManager = null!;
    private static InputManager _inputManager = null!;
    internal static GameEngineManager GameEngineManager = null!;
    private static GraphicManager _graphicManager = null!;
    private static FontManager _fontManager = null!;
    internal static MapManager MapManager = null!;
    internal static AssetManager AssetManager = null!;
    internal static InventoryManager InventoryManager = null!;
    private static ConsoleManager _consoleManager = null!;
    private static AutomapManager _automapManager = null!;
    internal static HudMessageManager HudMessageManager = null!;
    internal static FactionManager FactionManager = null!;
    internal static TranslationManager TranslationManager = null!;

    // Who's playing, the acting player, tics, GameState and the camera (Gameplay/GameSession.cs)
    internal static readonly GameSession Session = new();

    // The map being played's game-info entry (Gameplay/CurrentMapInfo.cs)
    static readonly CurrentMapInfo currentMapInfo = new(Session, () => GameEngineManager.GetGameInfo());

    // What the actors use of the game (Entities/Actors/ActorWorld.cs), built last in InitServices
    static Entities.Actors.ActorWorld actorWorld = null!;

    /*
    =============================================================================

                        TEXT, WINDOWS, LINE INPUT, RANDOM NUMBERS

    What ID_US gave the rest of the game, now in Ui/ (text and line input), Gameplay/RandomTable.cs
    and Gameplay/HighScore.cs; these forward to them.

    =============================================================================
    */

    static UiText ui = null!;               // made in InitServices
    static LineInput lineInput = null!;

    // The high score table: Wolf3D's, until InitHighScores puts in the game pack's
    // The settings and high scores config.cfg and controls.cfg keep (Configuration/GameSettings.cs)
    internal static readonly GameSettings Settings = new();

    internal static HighScore[] Scores { get => Settings.Scores; set => Settings.Scores = value; }
    internal static void InitHighScores() => Scores = HighScore.TableFor(GameEngineManager.GetGameInfo().HighScores, Scores);

    internal static void InitRandom(bool randomize) => Session.Random.InitRndT(randomize);
    internal static int NextRandom() => Session.Random.RndT();

    // Everything written to stdout from the start until the signon screen is done
    private static StartupOutput? startupOutput;

    // The signon screen's startup info (Ui/SignonPanel.cs)
    static SignonPanel signonPanel = null!;   // made in InitServices

    private static void CaptureStartupOutput() => startupOutput = StartupOutput.Capture();

    /// <summary>
    /// Stops keeping stdout and returns what startup wrote to it, which the console's
    /// scrollback starts with
    /// </summary>
    private static List<string> StopCapturingStartupOutput()
    {
        var lines = startupOutput?.Stop() ?? [];
        startupOutput = null;
        _consoleManager.AddToScrollback(lines);
        return lines;
    }

    // Blake Stone's text presenter and Wolf3D's articles (Ui/TextPresenter.cs, Ui/ArticleReader.cs,
    // made in InitServices)
    static TextPresenter textPresenter = null!;
    static ArticleReader articleReader = null!;
    internal static void PresenterMessageBox(string script, int? font = null) => textPresenter.PresenterMessageBox(script, font);
    internal static void EndText() => articleReader.EndText();

    /// <summary>
    /// A menu item's pages of presenter text (Blake Stone's instructions, story and ordering
    /// info) in the briefing window, with its pages-info-line and pages-music, until Esc
    /// </summary>
    internal static int ShowTextScreen(string textName)
    {
        textPresenter.ShowTextPages(textName, fromMenu: true);
        StartCPMusic(MenuSong);
        return 0;
    }
    // The high scores, and the level-end and victory screens (Ui/HighScoresScreen.cs,
    // Ui/IntermissionScreen.cs, made in InitServices)
    static HighScoresScreen highScoresScreen = null!;
    static IntermissionScreen intermissionScreen = null!;
    internal static void DrawHighScores() => highScoresScreen.DrawHighScores();

    static IntermissionHooks MakeIntermissionHooks() => new(
        ViewColorBorder: () =>
        {
            if (BorderCol != "VIEWCOLOR")
                DrawStatusBorder("VIEWCOLOR");
        },
        GiveEveryone: bonus =>
        {
            // Everyone's bonus, with others: each machine gives each player theirs alike
            foreach (var p in PlayerStates)
            {
                using var _ = ActAs(p);
                GivePoints(bonus);
            }
        },
        DrawScore: DrawScore,
        DrawPlayBorder: DrawPlayBorder,
        GameWon: () => { FindMenuItem(MainMenu, "savegame")?.Active = 0; },
        EndText: EndText,
        MapDisplayName: GetMapDisplayName,
        NewUnlocks: () => Unlocks.TakeNews(),
        Objective: name => MapManager.ObjectiveCounts.TryGetValue(name, out var count) ? (count.Done, count.Total) : null,
        Objectives: () => MapManager.ObjectiveCounts.Select(o => (o.Key, o.Value.Done, o.Value.Total)).ToList(),
        Item: name => InventoryManager.FindClass(name, "Inventory") is { } item
            ? (InventoryManager.GetCount(item), InventoryManager.GetIntProperty(item, "inventory.maxamount", 0))
            : null,
        PreviousRecord: () => PreviousLevelRecord,
        IsUnlocked: name => Unlocks.IsUnlocked(name),
        CountsAllKills: () => GameEngineManager.GetGameInfo().Stealth.UnseenNoKillsCountsAll,
        ScriptText: () => TallyText,
        Stat: name => StatValues.Get(name));

    // game-info's title-sequence screens, and Blake Stone's movies (Ui/TitleScreens.cs,
    // Ui/MoviePlayer.cs)
    static MoviePlayer moviePlayer = null!;     // made in InitServices
    static TitleScreens titleScreens = null!;

    static void DrawTitleText(TitleTextInfo text) => textPresenter.DrawTitleText(text);

    static bool randomStarted;

    internal static void InitRandomOnce()
    {
        if (randomStarted)
            return;

        InitRandom(true);

        randomStarted = true;
    }

    /// <summary>Builds the managers (Startup/GameServices.cs) and hooks them up</summary>
    private static void InitServices()
    {
        var serviceProvider = GameServices.Build(Session, Settings, () => actorWorld);

        GameEngineManager = serviceProvider.GetRequiredService<GameEngineManager>();
        _videoManager = serviceProvider.GetRequiredService<VideoManager>();
        _videoManager.PaletteCycles = () => GameEngineManager.GetGameInfo().PaletteCycles;
        AudioManager = serviceProvider.GetRequiredService<AudioManager>();
        _inputManager = serviceProvider.GetRequiredService<InputManager>();
        _graphicManager = serviceProvider.GetRequiredService<GraphicManager>();
        _fontManager = serviceProvider.GetRequiredService<FontManager>();
        MapManager = serviceProvider.GetRequiredService<MapManager>();
        AssetManager = serviceProvider.GetRequiredService<AssetManager>();
        InventoryManager = serviceProvider.GetRequiredService<InventoryManager>();
        InventoryManager.PlayerClass = () => PlayerState.PlayerClass;
        Session.ActingChanged = p => InventoryManager.SetHolder(p.Items);
        Session.GameModeChanged = mode => InventoryManager.ShareKeys = mode.IsCoopLike();
        SetActing(PlayerState);         // the inventory reads the acting player's items
        _consoleManager = serviceProvider.GetRequiredService<ConsoleManager>();
        _automapManager = serviceProvider.GetRequiredService<AutomapManager>();
        HudMessageManager = serviceProvider.GetRequiredService<HudMessageManager>();
        FactionManager = serviceProvider.GetRequiredService<FactionManager>();
        TranslationManager = serviceProvider.GetRequiredService<TranslationManager>();

        ui = new UiText(_graphicManager, _fontManager);

        positionalSounds = new PositionalSounds(AudioManager, Session);

        debugScreens = new DebugScreens(GameEngineManager, _videoManager, _inputManager, MapManager, Session);
        menuInput = new MenuInput(_inputManager, AudioManager, GameEngineManager, () => MouseEnabled, () => JoystickEnabled);
        menuDrawing = new MenuDrawing(_graphicManager, _videoManager, _fontManager, GameEngineManager, () => gameInfoSettings);
        menuLoop = new MenuLoop(menuDrawing, menuInput, _graphicManager, _videoManager, _inputManager, AudioManager, AssetManager);
        lineInput = new LineInput(_graphicManager, _inputManager, _videoManager, ui, menuInput.ReadAnyControl);
        doors = new Doors(GameEngineManager, AudioManager, MapManager, InventoryManager, HudMessageManager, Session,
            new DoorHooks(PlaySoundLocTile, DrawKeys, (x, y, opening, by) => gameScripts?.RunDoorHooks(x, y, opening, by) != false,
                DoorSeesThrough));
        pushWalls = new PushWalls(MapManager, AudioManager, Session, () => GameEngineManager.GetGameInfo().Pushwalls.Distance,
            () => GameEngineManager.GetGameInfo().Pushwalls.Speed)
        {
            MayPush = (x, y, dir) => gameScripts?.RunPushWallHooks(Session.Player, x, y, dir) != false,
            IsDoorSide = doors.IsDoorSide,
            JoinsAreas = () => GameEngineManager.GetGameInfo().Pushwalls.JoinsAreas,
            AreaNumberAt = doors.AreaNumberAt,
            ConnectAreas = doors.ConnectAreas,
        };
        wallSpriteBlocking = new WallSpriteBlocking(MapManager);
        lineOfSight = new LineOfSight(MapManager, doors, Session, WallSpriteBlocksLine);
        LevelAI = new LevelAI(MapManager, lineOfSight, positionalSounds, Session);
        hubs = new Hubs(GameEngineManager, MapManager, Session);       // before the switch actions, which switch things on other floors
        switchActions = MakeSwitchActions();
        smartSwitches = MakeSmartSwitches();
        destructibleWalls = MakeDestructibleWalls();
        projectileActions = MakeProjectileActions();
        lighting = MakeLighting();
        levelBodies = new LevelBodies(MapManager, doors, pushWalls, lighting, LevelAI, Session);
        consoleTargets = new ConsoleTargets(MapManager, lighting, Session);
        actorLights = MakeActorLights();
        seeThroughPosts = MakeSeeThroughPosts();
        pointDrawing = MakePointDrawing();
        weather = MakeWeather();
        spriteScaler = MakeSpriteScaler();
        wallSpriteDrawing = MakeWallSpriteDrawing();
        skyAndFlats = MakeSkyAndFlats();
        wallPosts = MakeWallPosts();
        wallHits = MakeWallHits();
        rayTrace = MakeRayTrace();
        frameInterpolation = new FrameInterpolation(MapManager, Session);
        particles = MakeParticles();
        spriteDrawing = MakeSpriteDrawing();
        spriteDrawing.Interpolation = frameInterpolation;
        playerBodies = new PlayerBodies(AssetManager, MapManager, InventoryManager, spriteDrawing, Session);
        viewBob = new ViewBob(InventoryManager, Session, () => Settings.Options.VehicleViewBob);
        Session.Camera.StepDip = () => viewBob.Dip;
        playerView = MakePlayerView();
        levelEditCommands = new LevelEditCommands(_consoleManager, AssetManager, MapManager, lighting, actorLights, weather, skyAndFlats,
            consoleTargets, Session, destructibleWalls);
        factionCommands = new FactionCommands(_consoleManager, AssetManager, MapManager, FactionManager, TranslationManager, consoleTargets, Session);
        frameRefresh = MakeFrameRefresh();
        frameRefresh.Interpolation = frameInterpolation;
        inputPolling = MakeInputPolling();
        automapInput = MakeAutomapInput();
        statusBarDrawing = MakeStatusBarDrawing();
        playArea = new PlayArea(_videoManager, statusBarDrawing);
        deathmatch = MakeDeathmatch();
        statusBarDrawing.ScoreShown = deathmatch.ScoreShown;
        AddObjectives();
        radar = MakeRadar();
        automapDrawing = MakeAutomapDrawing();
        playerClassRules = new PlayerClassRules(GameEngineManager, InventoryManager, Session);
        playerWeapons = MakePlayerWeapons();
        Loadouts = new Loadouts(() => GameEngineManager.GetGameInfo().Loadout, InventoryManager, playerClassRules, playerWeapons);
        playScreen = MakePlayScreen();
        viewSetup = new ViewSetup(_videoManager, playScreen, Render, playArea, Settings,
            () => GameEngineManager.GetGameInfo().MinViewSize);
        consoleDrawing = new ConsoleDrawing(_videoManager, _graphicManager, _fontManager, _consoleManager, playScreen, statusBarDrawing, playArea);
        debugCommands = new DebugCommands(_consoleManager, GameEngineManager, _videoManager, MapManager, doors, frameRefresh, debugScreens,
            playScreen, consoleTargets, Session,
            Settings);
        playerStats = MakePlayerStats();
        playerActions = MakePlayerActions();
        cheatCommands = new CheatCommands(_consoleManager, GameEngineManager, AssetManager, InventoryManager, MapManager, doors, statusBarDrawing,
            playerWeapons, playerClassRules, playerStats, frameRefresh, consoleTargets, Session,
            new CheatCommandsHooks(() => NewGamePlayerClass, playerClass => NewGamePlayerClass = playerClass, SetEyeHeight,
                () => playerUse.PressUse(), (button, frames) => inputPolling.PressButton(button, frames), hubs.UnlockAllFloors)
            {
                Loadouts = Loadouts,
                NewGameLoadout = () => newGames.NewGameLoadout,
                SetNewGameLoadout = picks => newGames.NewGameLoadout = picks,
            });
        playerUse = MakePlayerUse();
        playerMovement = MakePlayerMovement();
        playerAttacks = MakePlayerAttacks();
        projectiles = MakeProjectiles();
        actorSounds = new ActorSounds(MapManager, AudioManager, Session, PlaySoundLocActor);
        bjVictory = new BJVictory(MapManager, Session);
        missiles = MakeMissiles();
        weaponInHand = MakeWeaponInHand();
        pickups = MakePickups();
        playerThink = MakePlayerThink();
        playersManager = MakePlayers();
        newGames = new NewGames(GameEngineManager, InventoryManager, hubs, playersManager, playerClassRules, Session, Loadouts);
        hudMessageDrawing = MakeHudMessageDrawing();
        spectating = new Spectating(MapManager, _consoleManager, HudMessageManager, hudMessageDrawing, Session);
        playerCommands = new PlayerCommands(_consoleManager, MapManager, doors, playerClassRules, playersManager, playerThink, deathmatch, Session,
            Settings, new PlayerCommandsHooks(DrawPlayScreen, PlayerColor));
        scoreboard = MakeScoreboard();
        scoreboard.Match = deathmatch;
        netPlay = MakeNetPlay();
        netOverlay = MakeNetOverlay();
        netOverlay.Match = deathmatch;
        netOverlay.ViewTop = () => _videoManager.ToLayoutY(Render.ViewScreenY, roundUp: true);
        netOverlay.ViewRect = () => (Render.ViewScreenX, Render.ViewScreenY, Render.ViewWidth, Render.ViewHeight);
        hudMessageDrawing.TopReserved = netOverlay.MatchLineHeight;     // messages go under a match's line
        automapDrawing.TopReserved = netOverlay.MatchLineHeight;        // and the automap's stats
        objectiveMarkers = new ObjectiveMarkerDrawing(_videoManager, ui, Render, Session, Settings.Options, _automapManager, MapManager)
        {
            Match = deathmatch,
            TopReserved = netOverlay.MatchLineHeight,                   // and the objective markers
            Settings = () => GameEngineManager.GetGameInfo().ObjectiveMarkers,
        };
        automapDrawing.ObjectiveMarkers = objectiveMarkers;             // which the automap shows too
        Session.Camera.WantsChase = () => ControlSettings.ChaseCam && deathmatch.Objective?.ChaseCam(Session.LocalPlayer) == true;
        Session.Camera.IsOpenTile = (x, y) => x > 0 && y > 0 && x < MapManager.MapWidth - 1 && y < MapManager.MapHeight - 1
            && MapManager.TileMap[x, y] == 0;
        gameScripts = MakeGameScripts();
        MapManager.ActorAdded = gameScripts.ActorAdded;     // game.onactorspawn
        objectiveMarkers.LevelMarkers = () => Objectives.Markers();         // game-info objectives with marker: true
        objectiveMarkers.ScriptMarkers = gameScripts.Markers;               // game.marker
        puzzles = MakePuzzles();
        puzzlePanel = MakePuzzlePanel();
        playerUse.PuzzleSwitches = PuzzleSwitches;      // a switch's puzzle: only a success throws it
        levelMusic = new LevelMusic(GameEngineManager, AudioManager, Session) { ChooseSong = song => gameScripts.ChooseSong(song) };
        playKeys = MakePlayKeys();
        levelLoop = MakeLevelLoop();
        levelSetup = MakeLevelSetup();
        levelEntry = MakeLevelEntry();
        gameSaves = MakeGameSaves();
        saveCommands = new SaveCommands(_consoleManager, GameEngineManager, gameSaves, playScreen, Session);
        midGameJoin = MakeMidGameJoin();
        demos = MakeDemos();
        demoTracer = new DemoTracer(MapManager, doors, pushWalls, Session);
        demoCommands = new DemoCommands(_consoleManager, MapManager, demos, DemoBuffer, Session, demoTracer);
        menuDefs = new MenuDefs(AssetManager, GameEngineManager, _graphicManager, AudioManager);
        jukebox = new Jukebox(_inputManager, _videoManager, AudioManager, menuDrawing, menuLoop, menuDefs);
        RegisterMenuDefs();
        modsMenu = new ModsMenu(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager,
            menuDrawing, menuLoop, menuInput, menuDefs, ui, Session);
        videoMenu = new VideoMenu(AssetManager, _inputManager, AudioManager, _videoManager, menuDrawing, menuLoop, menuInput, menuDefs, Settings);
        soundMenu = new SoundMenu(AudioManager, _videoManager, menuDrawing, menuLoop, menuInput, menuDefs);
        controlMenus = new ControlMenus(AssetManager, _inputManager, AudioManager, _videoManager, menuDrawing, menuLoop, menuInput, menuDefs, ui, ControlSettings);
        customizeScreen = new CustomizeControlsScreen(AssetManager, _inputManager, AudioManager, _videoManager,
            menuDrawing, menuLoop, menuInput, menuDefs, ui, Controls,
            hidden: control => control.Equals(nameof(ButtonType.DropWeapon), StringComparison.OrdinalIgnoreCase)
                && !(GameEngineManager.GetGameInfo().WeaponLimit.Drop && playerClassRules.AnyWeaponLimit));
        textPresenter = new TextPresenter(AssetManager, _inputManager, AudioManager, _videoManager,
            _graphicManager, _fontManager, menuDrawing, menuInput);
        articleReader = new ArticleReader(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager,
            _graphicManager, menuInput, Session, textPresenter);
        highScoresScreen = new HighScoresScreen(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager,
            _graphicManager, menuDrawing, menuDefs, ui, lineInput, Session, Settings, FloorScore, map => LevelRecords.Get(map));
        intermissionScreen = new IntermissionScreen(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager,
            _graphicManager, menuDrawing, ui, Session, playArea, MakeIntermissionHooks());
        loadSaveScreen = new LoadSaveScreen(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager,
            _graphicManager, menuDrawing, menuLoop, menuInput, menuDefs, ui, lineInput, MakeLoadSaveHooks());
        multiplayerMenu = new MultiplayerMenu(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager,
            InventoryManager, _consoleManager, menuDrawing, menuLoop, menuInput, menuDefs, ui, lineInput, Session, netStart, MakeMultiplayerHooks());
        netGames = MakeNetGames();
        netCommands = new NetCommands(_consoleManager, multiplayerMenu, scoreboard, netPlay, Session);
        elevatorScreens = new ElevatorScreens(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager, _graphicManager,
            InventoryManager, MapManager, menuDrawing, textPresenter, hubs, Session, new ElevatorHooks(RadarTileColor, GetMapDisplayName));
        changeViewScreen = new ChangeViewScreen(AssetManager, _inputManager, AudioManager, _videoManager, menuDrawing, menuLoop, menuInput, ui,
            Settings, Session, new ChangeViewHooks(ShowViewSize, NewViewSize, () => viewSetup.AllowedViewSize(4)));
        optionsMenu = new OptionsMenu(_videoManager, menuDrawing, menuLoop, menuInput, menuDefs);
        aboutScreen = new AboutScreen(AssetManager, _inputManager, _videoManager, _graphicManager, menuDrawing, menuLoop, menuInput, menuDefs, () => updateNotice);
        updateNotice = new UpdateNotice(Updates.UpdateCheck.Default, GameEngineManager, AssetManager, _graphicManager, Session, aboutScreen.Open);
        gameOptionsMenu = new GameOptionsMenu(_videoManager, HudMessageManager, Settings.Options, menuDrawing, menuLoop, menuInput, menuDefs);
        playerDeath = MakePlayerDeath();
        newGameMenu = new NewGameMenu(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager, _graphicManager,
            menuDrawing, menuLoop, menuInput, menuDefs, textPresenter, InventoryManager, Session, StartNewGame, PlayerClasses,
            episode => Unlocks.IsOpen(episode), episode => Unlocks.HasLevelSelect(episode), (name, map) => Unlocks.IsOpen(name, map),
            map => LevelRecords.Get(map))
        {
            Loadouts = Loadouts,
            CurrentClass = () => NewGamePlayerClass ?? DefaultPlayerClass,
            PickedLoadout = () => newGames.NewGameLoadout,
            LoadoutChosen = picks => newGames.NewGameLoadout = picks,
        };
        controlPanel = new ControlPanel(GameEngineManager, AssetManager, _inputManager, AudioManager, _videoManager, menuDrawing, menuLoop,
            menuDefs, articleReader, highScoresScreen, soundMenu, controlMenus, changeViewScreen, () => gameInfoSettings, Session, MakeControlPanelHooks(),
            updateNotice);
        moviePlayer = new MoviePlayer(AssetManager, _videoManager, _inputManager, AudioManager, menuInput);
        mainGameLoop = MakeMainGameLoop();
        quickKeys = new QuickKeys(GameEngineManager, AssetManager, _videoManager, AudioManager, _inputManager, menuDrawing, menuLoop,
            controlPanel, gameSaves, levelMusic, frameRefresh, playScreen, Session,
            Settings, new QuickKeysHooks(UiRandom, ShowQuitScreens));
        hubActions = MakeHubActions();
        titleScreens = new TitleScreens(_videoManager, AudioManager, _inputManager, _graphicManager, AssetManager, menuDrawing, ui, moviePlayer,
            new TitleScreenHooks(
                DemoExists,
                demonumber => { PlayDemo(demonumber); return PlayState == PlayState.Abort; },
                ClearMargins,
                DrawHighScores,
                DrawTitleText));
        signonPanel = new SignonPanel(GameEngineManager, AssetManager, _videoManager, _inputManager, AudioManager,
            _graphicManager, _fontManager, ui, () => MouseEnabled, () => Scripts?.Loaded.Count ?? 0);

        titleLoop = new TitleLoop(GameEngineManager, AssetManager, _videoManager, _graphicManager, _inputManager, AudioManager, ui,
            signonPanel, titleScreens, demos, netGames, quickKeys, mainGameLoop, cheatCommands, warpRequest, Session,
            new TitleLoopHooks(() => IntroSong,
                (skill, episode, map) => NewGame(skill, episode, map)));

        // What the actors use of the game (Entities/Actors/ActorWorld.cs); the map hands it to each
        // as it joins the level, taking it (lazily, through the services) once actors are made
        actorWorld = new Entities.Actors.ActorWorld(GameEngineManager, AssetManager, AudioManager, InventoryManager,
            HudMessageManager, MapManager, FactionManager, lineOfSight, doors, positionalSounds, actorSounds, hudMessageDrawing,
            playerWeapons, playerAttacks, playerStats, playersManager, playerView, smartSwitches, LevelAI, Stealth, Objectives, Session)
        {
            KillChains = KillChains,
            LevelBonuses = LevelBonuses,
            Scripts = gameScripts,
        };
        playerStats.ExtraLifeForScore = LevelBonuses.ExtraLife;     // Blake Stone's EXTRA LIFE BONUS (Gameplay/LevelBonuses.cs)
        statusBarDrawing.ScoreText = () => LevelBonuses.ScoreText;  // and its "-ROLL-"

        // TODO: Remove circular dependencies here
    }

    /*
    =============================================================================

                                 LOCAL CONSTANTS

    =============================================================================
    */
    internal const long BaseFocalLength = GameConstants.FocalLength;

    const int ClassicViewWidth = 256;                   // size of view window
    const int ClassicViewHeight = 144;

    /*
    =============================================================================

                                GLOBAL VARIABLES

    =============================================================================
    */

    //
    // proejection variables
    //
    static int FocalLength { get => Render.FocalLength; set => Render.FocalLength = value; }
    static int ViewScreenX { get => Render.ViewScreenX; set => Render.ViewScreenX = value; }
    static int ViewScreenY { get => Render.ViewScreenY; set => Render.ViewScreenY = value; }
    static int ViewWidth { get => Render.ViewWidth; set => Render.ViewWidth = value; }
    static int ViewHeight { get => Render.ViewHeight; set => Render.ViewHeight = value; }
    static short CenterX { get => Render.CenterX; set => Render.CenterX = value; }
    static int ShootDelta { get => Render.ShootDelta; set => Render.ShootDelta = value; }   // pixels away from CenterX a target can be
    static int HeightNumerator { get => Render.HeightNumerator; set => Render.HeightNumerator = value; }

    static bool GameChosen { get => Session.GameChosen; set => Session.GameChosen = value; }

    //
    // Command line parameter variables
    //
    static readonly WarpRequest warpRequest = new();    // --warp, --skill, --start

    // The logo and progress bar the window shows while the assets are read (Ui/LoadingScreen.cs)
    static readonly LoadingScreen loadingScreen = new();

    /// <summary>Runs the game: what Main does (GameHost.cs)</summary>
    internal static void Run(string[] args)
    {
        ConsoleWindow.OpenIfAsked(args);
        CrashReport.Install();     // (SDL is found by NativeSdl, from when this assembly loads)

        // What startup prints is shown on the signon screen as warnings
        CaptureStartupOutput();

        // Relative mod paths are made full here, before GameFolder.Use can move away from the
        // folder they mean
        var (gameParams, modPaths) = StartupArgs.Parse(args, Console.Error);
        GameFolder.Use();

        // --make-mod writes a raw data mod and quits, without a window (Startup/MakeModCommand.cs)
        if (!string.IsNullOrWhiteSpace(gameParams.MakeMod))
        {
            startupOutput?.Stop();
            startupOutput = null;
            Environment.ExitCode = MakeModCommand.Run(gameParams, Console.Out);
            return;
        }

        InitServices();
        GameEngineManager.Init(gameParams, modPaths);
        SetNetParams(gameParams);     // --host, --join, --port, --name (Networking/NetGames.cs)
        Session.Random.Seed = gameParams.Seed;      // --seed (Gameplay/RandomTable.cs)
        warpRequest.SetParams(gameParams);  // --warp, --skill, --start (Gameplay/WarpRequest.cs)

        // The window opens now, as the saved settings have it, to show startup's progress while
        // the assets are read (Ui/LoadingScreen.cs); InitGame sets it up for the game
        _videoManager.OpenWindow(GameEngineManager.ReadVideoConfig());
        loadingScreen.Open(_videoManager.WindowHandle);

        // The Mods menu's choices (mods.cfg, per game), then the command line's (a standalone game's
        // own is there; it still loads first: ModSource.InLoadOrder)
        var configMods = ModsConfig.Read(GameEngineManager.GetConfigFilePath(ModsConfig.FileName));
        try
        {
            // Mods' modinfo.yaml pfwolf ranges are checked against this build's version (PFWolf.csproj),
            // and a mod without the mods it needs isn't loaded
            AssetManager.EngineVersion = typeof(GameHost).Assembly.GetName().Version;
            AssetManager.LeaveOutUnmetDependencies = true;
            AssetManager.Load(GameEngineManager.GamePackId, GameEngineManager.GameReleaseId, configMods.Concat(modPaths),
                loadingScreen.Step);
            // Animated pictures in menus and the status bar play in real time; the view's walls,
            // flats and sky go by the level's clock instead (WorldTexture)
            AssetManager.AnimationClock = () => (int)GameEngineManager.GetTimeCount();
            AudioManager.PrerenderSounds();     // in the background, so no sound is first made mid-game
        }
        catch (Exception e) when (e is DataFilesException or DataFileReadException)
        {
            // Nothing is set up yet to shut down, and there are no settings to keep
            Console.Error.WriteLine(e.Message);
            GameEngineManager.Error(e.Message);
            Environment.Exit(1);
        }
        loadingScreen.Step(LoadingScreen.Starting);
        RegisterActorActions();
        LoadScripts();      // after the built-in actions, which a script's can't replace (Scripting/GameScripts.cs)
        Entities.Actors.Monster.CheckClasses(AssetManager.GetActorMetadata());
        FactionManager.CheckClasses(AssetManager.GetActorMetadata());
        TranslationManager.CheckDefinitions(AssetManager.GetActorMetadata(), FactionManager.Table);
        foreach (var problem in particles.CheckDefinitions())      // particles.yaml (Rendering/Particles.cs)
            Console.WriteLine(problem);
        RegisterConsoleCommands();
        gameScripts.RegisterCommands();     // the scripts' own (game.command), once the game's are in

        //CheckParameters(args); // Remove

        CheckForEpisodes();

        // The game's own default keys (game-info default-controls), before the config's are read over them
        foreach (var problem in Controls.SetGameDefaults(GameEngineManager.GetGameInfo().DefaultControls))
            Console.WriteLine($"game-info default-controls: {problem}");

        updateNotice.Start();     // in the background, while the signon screen is up: the main menu says when a newer version is out

        InitGame();

        // After the config is read, so these can override its settings: the controls and binds
        // saved on the last exit, then the player's own autoexec.cfg, then any --exec commands.
        _consoleManager.ExecFile(GameEngineManager.GetConfigFilePath(GameEngineManager.ControlsFileName));
        _consoleManager.ExecFile(GameEngineManager.GetConfigFilePath(GameEngineManager.BindsFileName));
        GameEngineManager.SettingsLoaded = true;      // from here on, saving them keeps what was loaded
        _consoleManager.ExecFile(GameEngineManager.GetConfigFilePath(GameEngineManager.AutoexecFileName));

        // --cheats: the debug keys and cheat commands from the start, as Shift+Alt+Backspace opens them
        if (gameParams.Cheats)
            DebugOk = 1;

        if (!string.IsNullOrWhiteSpace(gameParams.Exec))
            _consoleManager.Execute(gameParams.Exec);

        DemoLoop();

        GameEngineManager.Quit("Demo loop exited???");
    }

    private static void InitGame()
    {
        bool didjukebox = false;
        var theme = AssetManager.FindInGamePack<ColorThemeAsset>("colors");
        if (!GameEngineManager.GameParams.NoWait)
            loadingScreen.Hold();   // the logo stays long enough to see when loading was quick
        loadingScreen.Close();      // the game's renderer takes the window over
        _videoManager.Init(theme, GameEngineManager.ReadVideoConfig());
        _graphicManager.MenuBackdrop = GameEngineManager.GetGameInfo().Menu.Backdrop;
        _graphicManager.MenuStripe = GameEngineManager.GetGameInfo().Menu.Stripe;
        ReadFadeStyles();
        _inputManager.Init(_videoManager.FullScreen);
        
        PixelAngle = new short[_videoManager.ScreenWidth];
        WallHeight = new short[_videoManager.ScreenWidth];
        _videoManager.VideoModeChanged += OnVideoModeChanged;

        //AppDomain.CurrentDomain.ProcessExit += (s, e) => SDL.SDL_Quit();

        SignonScreen();

        _videoManager.Update();

        InitRandomOnce();

        //
        // build some tables
        //
        InitDigiMap();

        InitHighScores();
        GameEngineManager.ReadConfig();

        // Set the help item ("Read This!", "Instructions") back to standard active
        FindHelpItem(MainMenu)?.Active = 1;
        MainItems.CurPos = 0;

        //
        // HOLDING DOWN 'M' KEY?
        //

        if (_inputManager.IsKeyDown(ScanCodes.M))
        {
            DoJukebox();
            didjukebox = true;
        }

        //
        // load in and lock down some basic chunks
        //
        BuildTables();          // trig tables

        NewViewSize(ViewSize);

        //
        // initialize variables
        //
        _videoManager.InitRedShifts();

        var startupLines = StopCapturingStartupOutput();
        if (!didjukebox)
            FinishSignon(startupLines);
    }

    // A new render size needs per-column tables for the new width and the view placed again;
    // FullScreen takes the mouse, a window gives it back.
    private static void OnVideoModeChanged(object? sender, VideoSettings previous)
    {
        var current = _videoManager.Settings;

        if (current.RenderWidth != previous.RenderWidth || current.RenderHeight != previous.RenderHeight
            || current.EffectiveUiScale != previous.EffectiveUiScale)
        {
            PixelAngle = new short[_videoManager.ScreenWidth];
            WallHeight = new short[_videoManager.ScreenWidth];
            NewViewSize(ViewSize);
        }

        if (current.Fullscreen != previous.Fullscreen)
            _inputManager.SetMouseGrab(current.Fullscreen);
    }

    // Fade styles and lengths, the death screen and the weapon in hand, from game-info
    // (Gameplay/GameInfoSettings.cs); ordinary fades use _videoManager.FadeStyle and FadeTics
    static GameInfoSettings gameInfoSettings = new();
    internal static FadeStyle LevelFadeStyle => gameInfoSettings.LevelFadeStyle;
    internal static int LevelFadeTics => gameInfoSettings.LevelFadeTics;
    internal static int DeathTurnSpeed => gameInfoSettings.DeathTurnSpeed;
    internal static int? DeathDropHeight => gameInfoSettings.DeathDropHeight;
    internal static int DeathDropSpeed => gameInfoSettings.DeathDropSpeed;
    internal static double WeaponScale => gameInfoSettings.WeaponScale;
    internal static readonly WeaponBob WeaponBob = new(Settings);

    private static void ReadFadeStyles()
    {
        gameInfoSettings = GameInfoSettings.Read(GameEngineManager.GetGameInfo());
        _videoManager.FadeStyle = gameInfoSettings.ScreenFadeStyle;
        _videoManager.FadeTics = gameInfoSettings.ScreenFadeTics;
        // The Game Options settings' defaults, before config.cfg's choices are read
        Settings.Options.UseGameDefaults(GameEngineManager.GetGameInfo());
    }

    // From the signon through the title loop to the games it starts (Ui/TitleLoop.cs)
    static TitleLoop titleLoop = null!;     // made in InitServices

    private static void SignonScreen() => titleLoop.SignonScreen();
    internal static void ClearMargins() => titleLoop.ClearMargins();
    private static void FinishSignon(List<string> startupLines) => titleLoop.FinishSignon(startupLines);
    private static void DemoLoop() => titleLoop.DemoLoop();
    static void ApplyPendingWarpStart() => titleLoop.ApplyPendingWarpStart();

    // Starting a new game, and the skills (Gameplay/NewGames.cs)
    static NewGames newGames = null!;       // made in InitServices

    internal static SkillInfo CurrentSkill => newGames.CurrentSkill;
    internal static short DemoSkill => newGames.DemoSkill;
    /// <summary>The class the next new game is played as (the `PlayerClass` command); null for the default</summary>
    internal static string? NewGamePlayerClass { get => newGames.NewGamePlayerClass; set => newGames.NewGamePlayerClass = value; }
    internal static void NewGame(short difficulty, EpisodeInfo epInfo, MapInfo mapInfo, string? playerClass = null,
        IReadOnlyList<string>? loadout = null) =>
        newGames.NewGame(difficulty, epInfo, mapInfo, playerClass, loadout);
    private record DigiMapEntry
    {
        public DigiMapEntry(string sound, int index, int channel)
        {
            this.Sound = sound;
            this.Index = index;
            this.Channel = channel;
        }

        public string Sound;
        public int Index;
        public int Channel;
    }

    static void InitDigiMap()
    {
      //  foreach (var sound in DigitizedSoundMappings.NameIndexMap)
      //  {
         //   AudioManager.SD_PrepareSound(sound);
     //   }
    }

    // The view's size and the projection (Rendering/ViewSetup.cs)
    static ViewSetup viewSetup = null!;     // made in InitServices

    internal static void NewViewSize(int width) => viewSetup.NewViewSize(width);
    // Where the play area is, between the status bars (Ui/PlayArea.cs)
    static PlayArea playArea = null!;       // made in InitServices
    internal static void ShowViewSize(int width) => viewSetup.ShowViewSize(width);

    internal static void DoJukebox() => jukebox.DoJukebox();

    // The sine, cosine and fine tangent tables (Rendering/TrigTables.cs)
    internal static void BuildTables() => TrigTables.BuildTables();
}
