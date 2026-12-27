using PFWolf.Assets;
using PFWolf.Configuration;
using PFWolf.Entities.Actors;
using PFWolf.Extensions;
using PFWolf.Managers;
using PFWolf.Scripting;
using SDL2;
using System.Text;
using static SDL2.SDL;

namespace PFWolf;

// GameHost's game flow wiring: starting and playing levels, demos, saving and loading, hubs, scripts
internal static partial class GameHost
{
    // ==== WL_GAME ================================================================================

    /*
=============================================================================

                             GLOBAL VARIABLES

=============================================================================
*/
    internal static GameState GameState { get => Session.GameState; set => Session.GameState = value; }
    static string BorderCol { get => Session.BorderCol; set => Session.BorderCol = value; } // color of the Change View/Ingame border

    // The game from its first level to its end (Gameplay/MainGameLoop.cs)
    static MainGameLoop mainGameLoop = null!;       // made in InitServices

    static MainGameLoop MakeMainGameLoop() => new(GameEngineManager, AssetManager, _videoManager, AudioManager, _inputManager,
        InventoryManager, statusBarDrawing, playScreen, levelMusic, levelLoop, playerMovement, playerDeath, demos, deathmatch, scoreboard,
        netPlay, hubs, controlPanel, intermissionScreen, highScoresScreen, textPresenter, moviePlayer, Session,
        Settings, new MainGameLoopHooks(on => AutosavePending = on, EnterLevel, LeaveLevel,
            MarkLevelStart, ApplyPendingWarpStart, AlignPlayerInElevator, ShowLevelStartMessage, name => articleReader.ShowText(name),
            LevelWon, () => hubActions.WarpIn(newLevel: true),
            () =>
            {
                bool asked = false;
                bool loaded = gameSaves.QuickLoadAfterDeath(question => { asked = true; return menuLoop.Confirm(question, GameConstants.MaxY) != 0; });
                if (asked && !loaded)
                    DrawPlayBorder();       // the question's box gone (bstone's DrawPlayBorder after it)
                return loaded;
            }));

    static PendingMapChange? PendingMapChange { get => mainGameLoop.PendingMapChange; set => mainGameLoop.PendingMapChange = value; }

    // Demos: played, recorded and asked for from the console (Gameplay/Demos.cs)
    static Demos demos = null!;     // made in InitServices

    static Demos MakeDemos() => new(AssetManager, GameEngineManager, _videoManager, AudioManager, ui, lineInput, DemoBuffer, levelMusic, levelLoop,
        Session, new DemosHooks((skill, episode, map, playerClass) => NewGame(skill, episode, map, playerClass), () => DemoSkill, DrawPlayScreen,
            SetupGameLevel, () => DemoTesting,
            DemoTestReport, () => IntroSong));

    internal static void PlayDemo(int demonumber) => demos.PlayDemo(demonumber);
    internal static bool DemoExists(int demonumber) => demos.DemoExists(demonumber);

    // playdemo, demotest, demotrace and recorddemo (Commands/DemoCommands.cs)
    static DemoCommands demoCommands = null!;       // made in InitServices

    // What demotrace writes down as a demo plays (Gameplay/DemoTracer.cs)
    static DemoTracer demoTracer = null!;       // made in InitServices

    /// <summary>Set while demotest runs: demos play without waiting, and each prints its report as it ends</summary>
    internal static bool DemoTesting { get => demoCommands.DemoTesting; set => demoCommands.DemoTesting = value; }
    internal static string DemoTestReport(int demonumber) => demoCommands.DemoTestReport(demonumber);

    // The screen around the view: status bar, border and "get psyched" (Ui/PlayScreen.cs)
    static PlayScreen playScreen = null!;       // made in InitServices

    static PlayScreen MakePlayScreen() => new(AssetManager, GameEngineManager, _videoManager, _graphicManager, _inputManager,
        statusBarDrawing, playerWeapons, radar, Render, playArea,
        Settings, Session, new PlayScreenHooks(PresenterMessageBox, (text, areaHeight) => menuDrawing.Message(text, areaHeight)));

    internal static void DrawPlayScreen() => playScreen.DrawPlayScreen();
    internal static void DrawPlayBorder() => playScreen.DrawPlayBorder();
    internal static void DrawPlayBorderSides() => playScreen.DrawPlayBorderSides();
    internal static void DrawStatusBorder(string color) => playScreen.DrawStatusBorder(color);
    internal static string GetMapDisplayName(string mapon) => playScreen.GetMapDisplayName(mapon);
    internal static void ShowLevelStartMessage(string script) => playScreen.ShowLevelStartMessage(script);

    // Setting up a level to play (Gameplay/LevelSetup.cs)
    static LevelSetup levelSetup = null!;       // made in InitServices

    static LevelSetup MakeLevelSetup() => new(GameEngineManager, MapManager, skyAndFlats, weather, lighting, doors, pushWalls,
        deathmatch, playersManager, playerClassRules, levelLoop, WeaponBob, LevelAI, Session,
        new LevelSetupHooks(() => CurrentSkill,
            loadout => MapLoadouts.Apply(loadout), () => Objectives.CountLevel(announce: !DemoPlayback && !DemoRecord, playerUse.ShowUnlockedSwitches(name => Unlocks.IsUnlocked(name)))));

    // Level objectives (Gameplay/Objectives.cs): sabotage targets, goal enemies
    static Objectives? _objectives;
    static Objectives Objectives => _objectives ??= new Objectives(MapManager, new ObjectiveHooks(
        () => GameEngineManager.GetGameInfo().Objectives,
        text => HudMessageManager.Localize(text),
        message => HudMessageManager.Show(HudMessageKind.Lock, message),
        LevelSwitches,
        (name, done, total) => gameScripts?.RunObjectiveHooks(name, done, total),
        () => destructibleWalls.LevelObjectives(),
        message => HudMessageManager.ShowToAll(HudMessageKind.Lock, message),
        (x, y) => destructibleWalls.DestructibleAt(x, y)?.Objective));

    // What the player has unlocked, from game to game (Gameplay/Unlocks.cs): starts-locked episodes
    static Unlocks? _unlocks;
    internal static Unlocks Unlocks => _unlocks ??= new Unlocks(() => GameEngineManager.GetConfigFilePath(Unlocks.FileName),
        () => GameEngineManager.GetGameInfo());

    /// <summary>A_Unlock, game.unlock: unlocks a name, but not while a demo plays back</summary>
    internal static bool Unlock(string name) => !DemoPlayback && Unlocks.Unlock(name);

    // The best done on each map, from game to game (Gameplay/LevelRecords.cs)
    static LevelRecords? _levelRecords;
    internal static LevelRecords LevelRecords => _levelRecords ??= new LevelRecords(() => GameEngineManager.GetConfigFilePath(LevelRecords.FileName));

    // The stats screens and scripts name: kill, game.objective.intel, item.DogTag... (Gameplay/StatValues.cs)
    static StatValues? _statValues;
    internal static StatValues StatValues => _statValues ??= new StatValues(new StatSources(
        Game: () => GameState,
        LevelObjectives: () => MapManager.ObjectiveCounts,
        FinishedLevels: () => Session.LevelRatios,
        Maps: () => GameEngineManager.GetGameInfo().Maps,
        Item: name => InventoryManager.FindClass(name, "Inventory") is { } item
            ? (InventoryManager.GetCount(item), InventoryManager.GetIntProperty(item, "inventory.maxamount", 0))
            : null,
        Records: () => LevelRecords.Maps.Select(map => LevelRecords.Get(map)!),
        MapDisplayName: GetMapDisplayName,
        FormatTime: FormatPlayTime));

    /// <summary>
    /// A level's finished, before its tally: its record is bettered and the scripts' level-end
    /// hooks run (which may unlock what it earned). Not while a demo plays back.
    /// </summary>
    static void LevelWon(PlayState how)
    {
        PreviousLevelRecord = null;
        TallyText = null;
        if (DemoPlayback || GameState.MapOn is not { Length: > 0 } map)
            return;
        var result = CurrentLevelResult(map);
        PreviousLevelRecord = LevelRecords.Get(map);
        LevelRecords.Record(map, result);
        var exit = how switch
        {
            PlayState.SecretLevel => "secret",
            PlayState.Victorious => "victory",
            _ => "exit",
        };
        gameScripts.RunLevelEndHooks(map, result, exit);
        TallyText = gameScripts.RunTallyHooks(map, result, exit);
    }

    /// <summary>What the scripts say on the finished level's tally (game.ontally), or null</summary>
    internal static string? TallyText { get; private set; }

    /// <summary>The finished level's best before this finish bettered it (the level-end screen's silver stars)</summary>
    internal static LevelResult? PreviousLevelRecord { get; private set; }

    /// <summary>What the level being played has come to so far</summary>
    internal static LevelResult CurrentLevelResult(string map)
    {
        var gameInfo = GameEngineManager.GetGameInfo();
        int par = gameInfo.Maps.TryGetValue(map, out var info) ? info.ParTime : 0;
        // game-info stealth unseen-no-kills-counts-all: an infiltration counts every kill
        bool allKills = gameInfo.Stealth.UnseenNoKillsCountsAll && IntermissionScreen.UnseenNoKills(Session.PlayerState, GameState);
        return new LevelResult
        {
            Kills = allKills ? GameState.KillTotal : GameState.KillCount, KillTotal = GameState.KillTotal,
            Secrets = GameState.SecretCount, SecretTotal = GameState.SecretTotal,
            Items = GameState.TreasureCount, ItemTotal = GameState.TreasureTotal,
            Time = GameState.TimeCount,
            Par = par,
            UnderPar = par > 0 && GameState.TimeCount < par * 70,
            Undetected = Session.PlayerState.Undetected,
            StealthKills = Session.PlayerState.StealthKills,
            Objectives = MapManager.ObjectiveCounts.ToDictionary(o => o.Key, o => (o.Value.Done, o.Value.Total), StringComparer.OrdinalIgnoreCase),
        };
    }

    // Every switch on the level: its switch walls' and its patches'
    static IEnumerable<MapSwitchTranslation> LevelSwitches()
    {
        var data = MapManager.GetMapData();
        for (int y = 0; y < MapManager.MapHeight; y++)
            for (int x = 0; x < MapManager.MapWidth; x++)
            {
                int tile = MapManager.TileMap[x, y];
                if (tile != 0 && (tile & GameConstants.BitDoor) == 0
                    && data.Walls.TryGetValue(tile & ~GameConstants.BitWall, out var wall) && wall.Switch is { } wallSwitch)
                    yield return wallSwitch;
                if (MapManager.GetPatch(x, y) is var patch and > 0 && data.Patches.TryGetValue(patch, out var patchDef)
                    && patchDef.Switch is { } patchSwitch)
                    yield return patchSwitch;
            }
    }

    // A map's starting loadout (Gameplay/MapLoadouts.cs)
    static MapLoadouts? _mapLoadouts;
    static MapLoadouts MapLoadouts => _mapLoadouts ??= new MapLoadouts(InventoryManager, playerWeapons, statusBarDrawing, Session);

    internal static void SetupGameLevel() => levelSetup.SetupGameLevel();

    // A player's death, and the death cam (Gameplay/PlayerDeath.cs)
    static PlayerDeath playerDeath = null!;     // made in InitServices

    static PlayerDeath MakePlayerDeath() => new(AssetManager, GameEngineManager, _videoManager, _inputManager, AudioManager,
        InventoryManager, HudMessageManager, MapManager, ui, frameRefresh, Render, playerClassRules, playerStats, playerWeapons,
        statusBarDrawing, pushWalls, projectiles, playScreen, intermissionScreen, Session, playArea,
        Settings, new PlayerDeathHooks(() => gameInfoSettings, ShowObituary, DrawHudMessages, RestoreLevelStart, () => levelEntry.LevelStartItems(), () => Vehicles.Tick()));

    internal static void StartDeathCam(Entities.Actors.Actor ob) => playerDeath.StartDeathCam(ob);
    internal static void ThinkDeathCam(Entities.Actors.Actor ob) => playerDeath.ThinkDeathCam(ob);
    static Entities.Actors.Actor? DeathCamSprite => playerDeath.DeathCamSprite;

    // ==== WL_PLAY ================================================================================

    internal static bool MadeNoise { get => Session.MadeNoise; set => Session.MadeNoise = value; }  // true when shooting or screaming

    internal static PlayState PlayState { get => Session.PlayState; set => Session.PlayState = value; }

    internal static int DebugOk { get => Session.DebugOk; set => Session.DebugOk = value; }

    // The acting player's pawn and controls, and this frame's tics (Gameplay/GameSession.cs)
    internal static Entities.Actors.PlayerPawn Player => Session.Player;

    //
    // control info
    //
    internal static bool MouseEnabled { get => ControlSettings.MouseEnabled; set => ControlSettings.MouseEnabled = value; }
    internal static bool JoystickEnabled { get => ControlSettings.JoystickEnabled; set => ControlSettings.JoystickEnabled = value; }

    // The keys, mouse buttons and joystick buttons bound to each button and automap key (Configuration/GameSettings.cs)
    internal static ControlBindings Controls => Settings.Controls;

    internal static int ViewSize { get => Settings.ViewSize; set => Settings.ViewSize = value; }

    internal static bool DemoRecord { get => Session.DemoRecord; set => Session.DemoRecord = value; }
    internal static bool DemoPlayback { get => Session.DemoPlayback; set => Session.DemoPlayback = value; }
    // A demo's controls (Gameplay/DemoBuffer.cs)
    internal static readonly DemoBuffer DemoBuffer = new();

    //
    // current user input: gathered each frame by PollControls into LocalCmd, which is all the
    // game itself reads (through the player's PlayerInput) (Gameplay/InputPolling.cs)
    //
    static InputPolling inputPolling = null!;       // made in InitServices

    static InputPolling MakeInputPolling() => new(_inputManager, _consoleManager, _automapManager, Controls, ControlSettings,
        frameRefresh, DemoBuffer, Session,
        new InputPollingHooks(() => NetChatting, () => NetLeavePrompt, () => DemoTesting, RouteMovementToAutomap), Settings.Options);

    static TicCmd LocalCmd => inputPolling.LocalCmd;

    // The mouse look and controller settings (Configuration/ControlSettings.cs)
    internal static ControlSettings ControlSettings => Settings.ControlSettings;

    /*
    =============================================================================

                                                     LOCAL VARIABLES

    =============================================================================
    */

    // The level's song (Gameplay/LevelMusic.cs)
    static LevelMusic levelMusic = null!;       // made in InitServices

    // The keys during play (Ui/PlayKeys.cs)
    static PlayKeys playKeys = null!;       // made in InitServices

    static PlayKeys MakePlayKeys() => new(AssetManager, _videoManager, _inputManager, AudioManager, _graphicManager, GameEngineManager,
        _consoleManager, _automapManager, InventoryManager, menuDrawing, inputPolling, statusBarDrawing, playerWeapons, playerClassRules,
        levelMusic, frameRefresh, Session,
        Settings, new PlayKeysHooks(() => NetChatting, NetChatKeys, NetCheckKeys,
            ToggleAutomap, HandleAutomapKey, DrawPlayBorder, DrawPlayBorderSides,
            OpenControlPanel, DrawPlayScreen, PopupMap,
            key => HudMessageManager.Show(HudMessageKind.Other, key),
            () => puzzles?.LocalPuzzle != null && !Session.DemoRecord,      // a demo keeps no Esc: it backs out of nothing there
            (script, font) => playScreen.ShowPauseMessage(script, font)));

    // Playing a level, a frame at a time (Gameplay/LevelLoop.cs)
    static LevelLoop levelLoop = null!;     // made in InitServices

    static LevelLoop MakeLevelLoop() => new(_inputManager, _videoManager, _consoleManager, _automapManager, HudMessageManager, MapManager,
        frameRefresh, inputPolling, playKeys, doors, pushWalls, TimedSwitches, FloorDamage, playerView, lighting, gameScripts, deathmatch, netPlay, LevelAI, Session,
        new LevelLoopHooks(() => DemoTesting, TickPlayerBodies, UpdateSoundListener, UpdateAutomap, () => AutosavePending, AutoSaveGame,
            () => { ZoneAmbience.Tick(); ZoneReverb.Tick(); },
            () => demoTracer.AfterFrame(), () => LevelTimer.Tick(), () => playScreen.ShowQuickInstructions(), () => destructibleWalls.Tick(),
            particles.Tick, particles.Reset, Puzzles, TickPlacedSounds, LevelBonuses, tics => statusBarDrawing.TickScore(tics),
            WorldTimeScale256, () => playerStats.TickWaitingFace()));

    // The slowest of every player's running powerup.timescale, in 256ths (Gameplay/Powerups.cs)
    static int WorldTimeScale256()
    {
        int scale = 256;
        foreach (var p in Session.Players)
        {
            if (p.Health <= 0)
                continue;
            using var _ = Session.ActAs(p);
            scale = Math.Min(scale, Gameplay.Powerups.TimeScale256(InventoryManager));
        }
        return scale;
    }

    // Bonuses for getting all of something on a level (Gameplay/LevelBonuses.cs)
    static LevelBonuses? _levelBonuses;
    static LevelBonuses LevelBonuses => _levelBonuses ??= new LevelBonuses(Session, new LevelBonusHooks(
        () => GameEngineManager.GetGameInfo().LevelBonuses,
        LevelBonusStat,
        (player, points) =>
        {
            using var _ = Session.ActAs(player);
            playerStats.GivePoints(points);
        },
        (player, health) =>
        {
            using var _ = Session.ActAs(player);
            playerStats.HealSelf(health);
        },
        (player, item, amount) =>
        {
            using var _ = Session.ActAs(player);
            if (InventoryManager.CreateActor(item) is Entities.Actors.Inventory inventoryItem)
                playerStats.TryApplyInventory(inventoryItem, amount);
            else
                Console.WriteLine($"level-bonuses: no item '{item}' to give.");
        },
        (message, style) => HudMessageManager.ShowToAll(HudMessageKind.Other, message, style),
        PlayPlayerSound,
        style => HudMessageManager.FindStyle(style).Duration,
        () => statusBarDrawing.DrawScore()));

    // A level bonus's `when`: (got, total) on the level in play
    static (int Got, int Total)? LevelBonusStat(string when)
    {
        var game = Session.GameState;
        return when.Trim().ToLowerInvariant() switch
        {
            "kills" => (game.KillCount, game.KillTotal),
            "points" => (game.PointsCount, game.PointsTotal),
            "treasure" => (game.TreasureCount, game.TreasureTotal),
            "secrets" => (game.SecretCount, game.SecretTotal),
            "informants" => (hubs.InformantsAlive(), hubs.InformantTotal),
            _ => null,
        };
    }

    // Sounds placed in the world, once the listener's moved: what shut doors leave of them
    // (Gameplay/SoundMuffling.cs), then the loops from actors (Gameplay/LoopSounds.cs)
    static void TickPlacedSounds(uint tics)
    {
        SoundMuffling.Tick();
        AudioManager.TickMuffling((int)tics);
        LoopSounds.Tick(tics);
    }

    // Sounds looping from actors (Gameplay/LoopSounds.cs): actordefs loopsound, loop-sound
    static LoopSounds? _loopSounds;
    static LoopSounds LoopSounds => _loopSounds ??= new LoopSounds(MapManager, AudioManager, Session);

    // Placed sounds quieter through shut doors (Gameplay/SoundMuffling.cs): Game Options' Sound
    // Muffling, as strong as game-info's sound-muffle
    static SoundMuffling? _soundMuffling;
    static SoundMuffling SoundMuffling => _soundMuffling ??= MakeSoundMuffling();

    static SoundMuffling MakeSoundMuffling()
    {
        var muffling = new SoundMuffling(MapManager, Session, () => Settings.Options.SoundMuffling,
            () => GameEngineManager.GetGameInfo().SoundMuffle ?? SoundMuffling.DefaultStrength);
        AudioManager.MuffleAt = muffling.At;
        return muffling;
    }

    // A level against the clock (Gameplay/LevelTimer.cs): game-info map time-limit
    static LevelTimer? _levelTimer;
    static LevelTimer LevelTimer => _levelTimer ??= new LevelTimer(Session, currentMapInfo, new LevelTimerHooks(
        () =>
        {
            // A script may see to it instead (game.ontimeup)
            if (gameScripts.RunTimeUpHooks())
                return;

            // A level that time-limit-completes is got through by lasting (End of Destiny's)
            if (GameState.MapOn is { } timedMap && GameEngineManager.GetGameInfo().Maps.TryGetValue(timedMap, out var timedInfo)
                && timedInfo.TimeLimitCompletes)
            {
                PlayState = PlayState.Completed;
                return;
            }

            // Time's up: every player still standing dies, with nothing to blame
            foreach (var p in Session.Players.Where(p => p.Health > 0).ToList())
            {
                using var _ = Session.ActAs(p);
                playerStats.Kill(null);
            }
        },
        () => { if (!statusBarDrawing.IsOverlay) statusBarDrawing.DrawLevelTimer(); }));

    // Zones' ambient sounds, and the scripts' game.ambient (Gameplay/ZoneAmbience.cs)
    static ZoneAmbience? _zoneAmbience;
    static ZoneAmbience ZoneAmbience => _zoneAmbience ??= new ZoneAmbience(Session, currentMapInfo, new ZoneAmbienceHooks(
        (x, y) => MapManager.GetZone(x, y),
        () => Stealth.WearingDisguise(Session.PlayerState),
        AudioManager.SetAmbient,
        AudioManager.TickAmbient));

    // Zones' reverb, and the scripts' game.reverb (Gameplay/ZoneReverb.cs)
    static ZoneReverb? _zoneReverb;
    static ZoneReverb ZoneReverb => _zoneReverb ??= new ZoneReverb(Session, currentMapInfo, new ZoneReverbHooks(
        (x, y) => MapManager.GetZone(x, y),
        (name, fadeTics) => AudioManager.SetReverb(name, fadeTics),
        AudioManager.TickReverb));

    // ==== WL_DEF =================================================================================

    // The game's constants (Gameplay/GameConstants.cs)
    internal const int MaxTics = GameConstants.MaxTics;
    internal const int BitDoor = GameConstants.BitDoor;
    internal const int Angles = GameConstants.Angles;
    internal const int TextureSize = GameConstants.TextureSize;

    internal static void ClearMemory() => AudioManager.StopAll();

    // Sounds placed where things are, heard from the camera (Gameplay/PositionalSounds.cs)
    static PositionalSounds positionalSounds = null!;       // made in InitServices

    internal static void PlaySoundLocTile(string s, int tx, int ty) => positionalSounds.PlaySoundLocTile(s, tx, ty);
    internal static void PlaySoundLocActor(string s, Entities.Actors.Actor ob) => positionalSounds.PlaySoundLocActor(s, ob);
    internal static void UpdateSoundListener() => positionalSounds.UpdateSoundListener();

    // ==== SaveGame ===============================================================================

    /*
    =============================================================================

                                    SAVE GAMES

    The file around a save (header, thumbnail, checksum) is SaveGames/SaveFile.cs's. Its body
    holds the game (GameState, level ratios, inventory), the level as it stands
    (WriteLevelBody), the weapon, and the hub clusters' levels kept as they were left
    (Gameplay/Hubs.cs). Saving and loading are SaveGames/GameSaves.cs; the level's part,
    SaveGames/LevelBodies.cs.

    =============================================================================
    */

    // Saving and loading the game, the autosave and the quick keys (SaveGames/GameSaves.cs)
    static GameSaves gameSaves = null!;     // made in InitServices

    static GameSaves MakeGameSaves() => new(GameEngineManager, AssetManager, _videoManager, _inputManager, _graphicManager,
        InventoryManager, MapManager, menuDrawing, playScreen, levelBodies, levelSetup, levelMusic, playersManager, weaponInHand,
        playerClassRules, playerStats, hubs, Settings, Session,
        new GameSavesHooks(saving => loadSaveScreen.Run(saving),
            () =>
            {
                StartGame = 1;
                //
                // CHANGE "READ THIS!" TO NORMAL COLOR
                //
                FindHelpItem(MainMenu)?.Active = 1;
            },
            () => levelLoop.StartLevel("loaded")))
    {
        TimedSwitches = TimedSwitches,
        PuzzleSwitches = PuzzleSwitches,
        Puzzles = Puzzles,
        Loadouts = Loadouts,
        AskScripts = kind => gameScripts.RunSaveHooks(Session.Player, kind),
    };

    static bool AutosavePending { get => gameSaves.AutosavePending; set => gameSaves.AutosavePending = value; }

    internal static void AutoSaveGame() => gameSaves.AutoSaveGame();
    internal static string FormatPlayTime(int tics) => SaveFile.FormatPlayTime(tics);

    // The menu's load and save actions: menudefs name them, so they keep their names
    internal static int RunLoadGame(int quick) => gameSaves.RunLoadGame(quick);
    internal static int RunSaveGame(int quick) => gameSaves.RunSaveGame(quick);

    // The load and save screens (Ui/LoadSaveScreen.cs, made in InitServices)
    static LoadSaveScreen loadSaveScreen = null!;
    private static LoadSaveHooks MakeLoadSaveHooks() => gameSaves.MakeLoadSaveHooks();

    // The level as it stands, as saves, hub levels and joining players hold it (SaveGames/LevelBodies.cs)
    static LevelBodies levelBodies = null!;     // made in InitServices

    static void WriteLevelBody(BinaryWriter bw) => levelBodies.WriteLevelBody(bw);
    static LevelBody ReadLevelBody(BinaryReader br) => levelBodies.ReadLevelBody(br);
    static List<Entities.Actors.Actor> ApplyLevelBody(LevelBody body, Func<int, Entities.PlayerState?>? ownerOf = null) =>
        levelBodies.ApplyLevelBody(body, ownerOf);

    // saves, autosave, save and load (Commands/SaveCommands.cs)
    static SaveCommands saveCommands = null!;       // made in InitServices

    // ==== Hubs ===================================================================================

    /*
    =============================================================================

                                    HUB CLUSTERS

    The hub state (the levels kept, the floors been on or unlocked, their stats) is
    Gameplay/Hubs.cs (made in InitServices); these forward to it. Entering and leaving a level,
    and the level start death goes back to, are Gameplay/LevelEntry.cs.

    =============================================================================
    */

    static Hubs hubs = null!;

    // The floor-select and teleporter screens (Ui/ElevatorScreens.cs, made in InitServices)
    static ElevatorScreens elevatorScreens = null!;

    // The level's overhead map, as the teleporter shows it
    internal static byte[] CaptureOverhead() => elevatorScreens.CaptureOverhead();

    // The game's popup map (game-info stats-popup) in the automap's place: false when it has none
    static bool PopupMap(bool aroundPlayer)
    {
        if (GameEngineManager.GetGameInfo().StatsPopup is not { } popup)
            return false;
        elevatorScreens.PopupMap(popup, aroundPlayer);
        return true;
    }

    static int FloorScore() => hubs.FloorScore();

    // Entering and leaving levels, and the level start death goes back to (Gameplay/LevelEntry.cs)
    static LevelEntry levelEntry = null!;       // made in InitServices

    static LevelEntry MakeLevelEntry() => new(MapManager, InventoryManager, hubs, levelSetup, playerMovement, Session,
        new LevelEntryHooks(() => VictoryRunning = false, CaptureOverhead,
            WriteLevelBody, ReadLevelBody, body => ApplyLevelBody(body),
            () =>
            {
                if (GameEngineManager.GetGameInfo().Rules.CloseDoorOnLeave)
                    doors.ShutDiagonalDoor(Session.Player.TileX, Session.Player.TileY);
            }));

    internal static bool EnterLevel() => levelEntry.EnterLevel();
    internal static void LeaveLevel() => levelEntry.LeaveLevel();
    internal static void MarkLevelStart() => levelEntry.MarkLevelStart();
    internal static bool RestoreLevelStart() => levelEntry.RestoreLevelStart();
    static void AlignPlayerInElevator(int lastx, int lasty, int panelWall) => levelEntry.AlignPlayerInElevator(lastx, lasty, panelWall);

    // The hub clusters' trigger actions: elevator, teleporters, unlocking floors, the detonator
    // and the victory run (Gameplay/HubActions.cs)
    static HubActions hubActions = null!;       // made in InitServices (or by RegisterActorActions without it)

    static HubActions MakeHubActions() => new(GameEngineManager, MapManager, AudioManager, _videoManager, _inputManager, InventoryManager,
        HudMessageManager, hubs, elevatorScreens, playScreen, frameRefresh, playerMovement, Session,
        new HubActionsHooks(change => PendingMapChange = change, PlaySoundLocActor,
            (actor, fromX, fromY, toX, toY) => gameScripts.RunTeleportHooks(actor, fromX, fromY, toX, toY)));

    internal static bool VictoryRunning { get => hubActions.VictoryRunning; set => hubActions.VictoryRunning = value; }

    // ==== Scripting ==============================================================================

    // The Lua scripts and the API they get (Scripting/GameScripts.cs)
    static GameScripts gameScripts = null!;     // made in InitServices

    static GameScripts MakeGameScripts() =>
        new(AssetManager, MapManager, AudioManager, HudMessageManager, _consoleManager, TranslationManager,
            projectileActions ??= MakeProjectileActions(), Session, PlaySoundLocActor)
        {
            Unlock = Unlock,
            IsUnlocked = name => Unlocks.IsUnlocked(name),
            Ambient = (sound, fadeTics, layer) => ZoneAmbience.SetScriptAmbient(sound, fadeTics, layer),
            Reverb = (name, fadeTics) => ZoneReverb.SetScriptReverb(name, fadeTics),
            ParticleSystem = () => particles,
            Record = map => LevelRecords.Get(map),
            Stat = name => StatValues.Get(name),
            AddObjective = (name, amount) => Objectives.Add(name, amount),
            CompleteObjective = (name, amount) => Objectives.Complete(name, amount),
            ShowText = ShowTextInLevel,
            Fade = ScriptFade,
            Transition = (style, tics) =>
            {
                Session.FizzleIn = true;
                Session.FizzleInStyle = style;
                Session.FizzleInTics = tics;
            },
            TakeInHand = (pawn, weapon) =>
            {
                using var _ = Session.ActAs(pawn.State);
                if (InventoryManager.FindClass(weapon, "Weapon") == null || !InventoryManager.Has(weapon))
                    return false;
                playerWeapons.TakeInHand(weapon);
                return true;
            },
            HeldWeapons = pawn =>
            {
                using var _ = Session.ActAs(pawn.State);
                return playerWeapons.OwnedWeapons();
            },
            CountItem = (pawn, item) =>
            {
                using var _ = Session.ActAs(pawn.State);
                return InventoryManager.GetCount(item);
            },
            TakeItem = (pawn, item, amount) =>
            {
                using var _ = Session.ActAs(pawn.State);
                return playerWeapons.TakeItem(item, amount);
            },
            HurtPlayer = TakeDamage,
            LivesChanged = pawn =>
            {
                // A dying player's are drawn once the death has taken its own (Gameplay/PlayerDeath.cs)
                using var _ = Session.ActAs(pawn.State);
                if (pawn.State.Health > 0)
                    statusBarDrawing.DrawLives();
            },
            DropWeapon = pawn =>
            {
                using var _ = Session.ActAs(pawn.State);
                return pickups.DropWeapon(whateverTheLimit: true);
            },
            MovePlayer = (pawn, dx, dy) =>
            {
                // As that player, and a script's onenter hears of a tile it's moved them onto
                using var _ = Session.ActAs(pawn.State);
                var (fromX, fromY) = (pawn.TileX, pawn.TileY);
                var moved = playerMovement.MoveBy(dx, dy);
                pawn.State.BodyCarriedX += moved.X;
                pawn.State.BodyCarriedY += moved.Y;
                if (pawn.TileX != fromX || pawn.TileY != fromY)
                    gameScripts.RunEnterHooks(pawn, pawn.TileX, pawn.TileY);
                return moved;
            },
            RemoveWall = (x, y, arch) => destructibleWalls.Remove(x, y, arch),
            BreakWall = (x, y) => destructibleWalls.Break(x, y),
            WallHealth = (x, y) => destructibleWalls.HealthLeft(x, y),
            DrawText = (text, x, y, font, color) => _graphicManager.DrawText(x, y, HudMessageManager.Localize(text),
                new Fonts.TextStyle(font ?? UiFonts.SmallFont, color ?? "White")),
            DrawPic = (name, x, y) => _graphicManager.DrawPic(name, x, y),
            DrawPicRegion = (name, sx, sy, width, height, x, y) => _graphicManager.DrawPicRegion(name, sx, sy, width, height, x, y),
            PicSize = name => _graphicManager.PicSize(name),
            ViewRect = ScriptViewRect,
            PlayMusic = _ =>
            {
                if (GameState.MapOn is { } map && GameEngineManager.GetGameInfo().Maps.ContainsKey(map))
                    levelMusic.StartMusic();        // game.music's song now (ChooseSong), or the level's own again
            },
            StartPuzzleFor = (player, name, args) => Puzzles.Start(player, name, args),
            PuzzlePanel = () => GameEngineManager.GetGameInfo().PuzzlePanel,
            DrawRect = (x, y, width, height, color) =>
            {
                if (width > 0 && height > 0)
                    _videoManager.Bar(x, y, width, height, color);
            },
            DrawLine = (x0, y0, x1, y1, color, thickness) => _videoManager.DrawLineScaledCoord(
                _videoManager.ScreenX((int)Math.Round(x0)), _videoManager.ScreenY((int)Math.Round(y0)),
                _videoManager.ScreenX((int)Math.Round(x1)), _videoManager.ScreenY((int)Math.Round(y1)),
                color, Math.Max(_videoManager.ToScreenLength(thickness), 1), 0, 0, _videoManager.ScreenWidth, _videoManager.ScreenHeight),
            DrawShade = (x, y, width, height, brightness) =>
            {
                int sx = _videoManager.ScreenX(x), sy = _videoManager.ScreenY(y);
                _videoManager.ShadeRegionScaledCoord(sx, sy, _videoManager.ScreenX(x + width) - sx, _videoManager.ScreenY(y + height) - sy,
                    _videoManager.GetDarkenTable((float)brightness));
            },
            MeasureText = (text, font) =>
            {
                _graphicManager.MeasureText(HudMessageManager.Localize(text), font, out var width, out var height);
                return (width, height);
            },
        };

    // ==== Puzzles ================================================================================

    // The puzzles players work (Gameplay/Puzzles.cs): a script's game.puzzle, opened by A_Puzzle,
    // game.startpuzzle or the puzzle command; made in InitServices, or by the actions without it
    static Puzzles? puzzles;
    static Puzzles Puzzles => puzzles ??= MakePuzzles();

    static Puzzles MakePuzzles() => new(Session, gameScripts ??= MakeGameScripts(), text => _consoleManager.Print(text))
    {
        SwitchEnded = (origin, result) => PuzzleSwitches.Ended(origin, result),
    };

    // Switches with a puzzle to work first: their fails, lockouts and broken ones (Gameplay/PuzzleSwitches.cs)
    static PuzzleSwitches? puzzleSwitches;
    static PuzzleSwitches PuzzleSwitches => puzzleSwitches ??= new PuzzleSwitches(MapManager, InventoryManager, Session, new PuzzleSwitchHooks(
        (name, args, origin) => Puzzles.Start(Session.Player, name, args, origin.X, origin.Y, origin.Tag, origin),
        (origin, sw) => playerUse.ThrowFor(origin, sw),
        message => HudMessageManager.Show(HudMessageKind.Lock, message)));

    // The local player's open puzzle drawn over the view (Ui/PuzzlePanel.cs)
    static PuzzlePanel puzzlePanel = null!;     // made in InitServices

    static PuzzlePanel MakePuzzlePanel() => new(_videoManager, _graphicManager, Puzzles, gameScripts,
        () => GameEngineManager.GetGameInfo().PuzzlePanel,
        () => (Render.ViewScreenX, Render.ViewScreenY, Render.ViewWidth, Render.ViewHeight),
        ScriptViewRect, text => HudMessageManager.Localize(text),
        () =>
        {
            if (Settings.ViewSize != 21)
                DrawPlayScreen();
        });

    // puzzle <name> [args...]: opens a puzzle for the player here, to try it (args as A_Puzzle's)
    static void PuzzleCommand(string[] args)
    {
        if (args.Length == 0)
        {
            var names = gameScripts?.PuzzleNames.ToList() ?? [];
            _consoleManager.Print(names.Count == 0 ? "No puzzles: a script makes one with game.puzzle" : $"Puzzles: {string.Join(", ", names)}");
            return;
        }
        if (Session.LocalPlayer?.Pawn is not { } pawn || GameState.MapOn == null)
        {
            _consoleManager.Print("puzzle: only in a level");
            return;
        }
        if (!Puzzles.Start(pawn, args[0], args[1..]))
            _consoleManager.Print($"puzzle: {args[0]} didn't open");
    }

    // The 3D view on the screen in the layout pixels text is drawn in (as the HUD messages find it), for game.onhud
    static (int X, int Y, int Width, int Height) ScriptViewRect()
    {
        int x = _videoManager.ToLayoutX(Render.ViewScreenX, roundUp: true), y = _videoManager.ToLayoutY(Render.ViewScreenY, roundUp: true);
        return (x, y, _videoManager.ToLayoutX(Render.ViewScreenX + Render.ViewWidth) - x, _videoManager.ToLayoutY(Render.ViewScreenY + Render.ViewHeight) - y);
    }

    // The script API's tests install it with no services: it's made then
    internal static void InstallScriptApi(ScriptHost host) => (gameScripts ??= MakeGameScripts()).InstallScriptApi(host);

    static ScriptHost? Scripts => gameScripts?.Scripts;
    static void LoadScripts() => gameScripts.LoadScripts();
    static void ScriptsCommand(string[] args) => gameScripts.ScriptsCommand(args);
    static void LuaCommand(string[] args) => gameScripts.LuaCommand(args);
}
