using PFWolf.Configuration;
using PFWolf.Extensions;

namespace PFWolf.Ui;

/// <summary>What the in-play keys need from the game</summary>
/// <param name="NetChatting">Typing something to say to the others: the keys are the line's</param>
/// <param name="NetChatKeys">The chat line's keys (Ui/NetOverlay.cs)</param>
/// <param name="NetCheckKeys">The keys in a game with others: Esc asks to leave (Ui/NetOverlay.cs)</param>
/// <param name="ToggleAutomap">Opens or shuts the automap (Ui/AutomapInput.cs)</param>
/// <param name="HandleAutomapKey">The automap's own keys while it's open: true if it took one</param>
/// <param name="DrawPlayBorder">Redraws the border around the view</param>
/// <param name="DrawPlayBorderSides">Redraws the border's sides</param>
/// <param name="ControlPanel">The menu, opened on a key (GameHost.OpenControlPanel)</param>
/// <param name="DrawPlayScreen">Redraws the play screen after the menu</param>
/// <param name="PopupMap">
/// The game's popup map in the automap's place (game-info stats-popup, Ui/ElevatorScreens.cs),
/// about the player with Shift held: false when it has none
/// </param>
/// <param name="ShowMessage">Shows a message (a $NAME language key) whatever the messages setting: the option keys' (Ui/OptionToggleKeys.cs)</param>
/// <param name="PuzzleOpen">Whether the player on this machine is working a puzzle (Gameplay/Puzzles.cs): Esc backs out of it then</param>
/// <param name="ShowPauseMessage">Shows game-info pause's message in the presenter's message box (Ui/PlayScreen.cs)</param>
internal sealed record PlayKeysHooks(
    Func<bool> NetChatting,
    Action NetChatKeys,
    Action<ScanCodes> NetCheckKeys,
    Action ToggleAutomap,
    Func<InputCode, bool> HandleAutomapKey,
    Action DrawPlayBorder,
    Action DrawPlayBorderSides,
    Action<ScanCodes> ControlPanel,
    Action DrawPlayScreen,
    Func<bool, bool>? PopupMap = null,
    Action<string>? ShowMessage = null,
    Func<bool>? PuzzleOpen = null,
    Action<string, int?>? ShowPauseMessage = null);

/// <summary>
/// The keys during play, once a frame (CheckKeys): the console, the automap, console binds,
/// Blake Stone's option keys, the original's cheat combos, pause, and the F-keys and Esc that
/// open the menu.
/// </summary>
internal sealed class PlayKeys(
    AssetManager assets,
    VideoManager video,
    InputManager inputManager,
    AudioManager audio,
    GraphicManager graphics,
    GameEngineManager engine,
    ConsoleManager console,
    AutomapManager automap,
    InventoryManager inventory,
    MenuDrawing draw,
    InputPolling polling,
    StatusBarDrawing statusBar,
    PlayerWeapons weapons,
    PlayerClassRules classes,
    LevelMusic music,
    FrameRefresh frame,
    GameSession session,
    Configuration.GameSettings settings,
    PlayKeysHooks hooks)
{
    OptionToggleKeys? optionKeys;

    // A controller's Esc button that backed out of a puzzle, still held: it doesn't open the menu
    // till it's let go of
    bool puzzleEscHeld;

    /// <summary>Wolf3D's cheat codes, when game-info has no cheats: MLI and the Keen one, BAT</summary>
    internal static readonly List<Assets.CheatCodeInfo> DefaultCheats =
    [
        new()
        {
            Keys = ["M", "L", "I"], Heal = true, AllKeys = true, AllWeapons = true, Ammo = 99, ResetScore = true, Time = 42000,
            Message = "$STR_CHEATER1\n$STR_CHEATER2\n\n$STR_CHEATER3\n$STR_CHEATER4\n$STR_CHEATER5",
        },
        new()
        {
            Keys = ["B", "A", "T"],
            Message = "Commander Keen is also\navailable from Apogee, but\nthen, you already know\nthat - right, Cheatmeister?!",
        },
    ];

    // The typed cheat keys so far, the newest last (bstone's jam_buff)
    readonly List<ScanCodes> typedCheatKeys = [];

    static ScanCodes[] CheatKeys(Assets.CheatCodeInfo cheat) =>
        [.. cheat.Keys.Select(key => Enum.TryParse<ScanCodes>(key, true, out var code) ? code : ScanCodes.None)];

    // Held: every one of its keys down at once
    bool HeldCheat(Assets.CheatCodeInfo cheat) =>
        cheat.Keys.Count > 0 && CheatKeys(cheat).All(key => key != ScanCodes.None && inputManager.IsKeyDown(key));

    // Typed: its keys pressed one after another (a key pressed twice running counts once, and
    // other keys don't break it, as bstone's), then Enter
    bool TypedCheat(Assets.CheatCodeInfo cheat, List<InputCode> pressed) =>
        TypedSequence(typedCheatKeys, CheatKeys(cheat), pressed.Select(input => input.Key), inputManager.IsKeyDown(ScanCodes.Return));

    /// <summary>
    /// Adds the keys just pressed that are the code's to <paramref name="typed"/> (one pressed
    /// twice running once), and whether the code's keys were the last typed and Enter is down:
    /// then <paramref name="typed"/> is cleared
    /// </summary>
    internal static bool TypedSequence(List<ScanCodes> typed, ScanCodes[] keys, IEnumerable<ScanCodes> pressed, bool enterDown)
    {
        if (keys.Length == 0 || keys.Contains(ScanCodes.None))
            return false;
        foreach (var key in pressed.Where(keys.Contains))
            if (typed.Count == 0 || typed[^1] != key)
            {
                typed.Add(key);
                if (typed.Count > 16)
                    typed.RemoveAt(0);
            }
        if (!enterDown || typed.Count < keys.Length || !typed.TakeLast(keys.Length).SequenceEqual(keys))
            return false;
        typed.Clear();
        return true;
    }

    /// <summary>What a cheat code does (game-info cheats)</summary>
    void RunCheat(Assets.CheatCodeInfo cheat, LanguageMetadata? language)
    {
        if (cheat.Heal)
            session.PlayerState.Health = classes.MaxHealth;
        if (cheat.AllKeys)
            foreach (var key in inventory.GetClassesDerivedFrom("Key"))     // every key there is (Wolf3D's gold and silver)
                inventory.Give(key, 1);
        if (cheat.ResetScore && !(cheat.KeepScoreInDebug && session.DebugOk != 0))
            session.PlayerState.Score = 0;
        session.GameState.TimeCount += cheat.Time;
        // every weapon the player's class may have (vanilla gave the next one up, and its best
        // weapon brought those below along); the best of them is taken in hand
        if (cheat.AllWeapons)
            weapons.GiveAllWeapons(classes.PlayerClassCanPickUp);
        if (cheat.Ammo > 0)
            weapons.GiveAllAmmo(cheat.Ammo);
        weapons.DrawWeapon();
        statusBar.DrawHealth();
        statusBar.DrawKeys();
        weapons.DrawAmmo();
        statusBar.DrawScore();

        if (!string.IsNullOrEmpty(cheat.InfoMessage))
            hooks.ShowMessage?.Invoke(cheat.InfoMessage);
        if (string.IsNullOrEmpty(cheat.Message))
            return;

        if (cheat.StopSounds)
            audio.StopAll();
        draw.Message(string.Join("\n", cheat.Message.Split('\n')
            .Select(line => line.StartsWith('$') ? line.ToLanguageText(language) : line)), GameConstants.MaxY);

        inputManager.ClearKeysDown();
        inputManager.Ack();

        if (settings.ViewSize < 18)
            hooks.DrawPlayBorder();
    }

    internal void CheckKeys()
    {
        var language = assets.GetText("en-us");
        ScanCodes scan;

        if (video.ScreenFaded || session.DemoPlayback)    // don't do anything with a faded screen
        {
            while (inputManager.TryTakePressedKey(out _)) { }     // nor fire binds for these keys later
            return;
        }

        //
        // command console: it only opens from here, so it's never up during a blocking menu or
        // screen with nothing drawing it. Once open, InputManager routes all keys to it.
        //
        if (console.IsOpen)
            return;

        // Typing something to say to the others: the keys are the line's (Ui/NetOverlay.cs)
        if (hooks.NetChatting())
        {
            hooks.NetChatKeys();
            return;
        }

        if (inputManager.IsKeyDown(ScanCodes.Grave) && !session.DemoRecord)
        {
            inputManager.ClearKeysDown();
            inputManager.ClearTextInput();
            automap.Close();
            console.Open();
            return;
        }

        //
        // automap, or the game's popup map in its place (not with others: it stops the game)
        //
        if (inputManager.IsButtonPressed(ButtonType.Automap) && !inputManager.IsButtonHeld(ButtonType.Automap))
        {
            bool shift = inputManager.IsKeyDown(ScanCodes.LShift) || inputManager.IsKeyDown(ScanCodes.RShift);
            if (!session.NetGame && hooks.PopupMap?.Invoke(shift) == true)
            {
                hooks.DrawPlayBorder();
                frame.LastTimeCount = (int)GameEngineManager.GetTimeCount();
                inputManager.CenterMouse();
                return;
            }
            hooks.ToggleAutomap();
        }

        //
        // console binds: run the command bound to each key or button pressed since the last
        // frame (never while recording, or the demo wouldn't match what was played)
        //
        var pressedInputs = new List<InputCode>();
        while (inputManager.TryTakePressedKey(out var pressed))
            pressedInputs.Add(InputCode.FromKey(pressed));
        pressedInputs.AddRange(polling.TakeFreshPresses());

        foreach (var input in pressedInputs)
        {
            if (hooks.HandleAutomapKey(input))        // the automap's own keys, while it's open
                continue;

            if (!session.DemoRecord && console.Binds.TryGetValue(input, out var boundCommand))
                console.Execute(boundCommand);
        }

        // Blake Stone's option keys: this machine's settings only, so with others too
        optionKeys ??= new OptionToggleKeys(inputManager, audio, settings.Options,
            () => statusBar.StatusBar.Get("heart-monitor")?.BeatSound != null, hooks.ShowMessage ?? (_ => { }));
        optionKeys.CheckKeys();

        scan = inputManager.GetLastKeyPressed();

        // Working a puzzle: Esc backs out of it, as the player's Esc button in the next frame's
        // controls (so it goes where the controls go); the menu comes on the next Esc
        bool escPressed = scan == ScanCodes.Escape || inputManager.IsButtonPressed(ButtonType.Esc);
        if (puzzleEscHeld && !inputManager.IsButtonPressed(ButtonType.Esc))
            puzzleEscHeld = false;
        if (escPressed && hooks.PuzzleOpen?.Invoke() == true)
        {
            polling.PressEscNextFrame = true;
            puzzleEscHeld = inputManager.IsButtonPressed(ButtonType.Esc);
            inputManager.ClearKeysDown();
            return;
        }
        if (puzzleEscHeld && scan != ScanCodes.Escape)
            return;

        // With others: no cheat keys, no pausing and no menus over the game; Esc asks to leave
        if (session.NetGame)
        {
            hooks.NetCheckKeys(scan);
            return;
        }

        //
        // SECRET CHEAT CODES: game-info cheats (Wolf3D's 'MLI' and 'BAT' when unset, Blake
        // Stone's typed 'JAM')
        //
        var cheats = engine.GetGameInfo().Cheats ?? DefaultCheats;
        foreach (var cheat in cheats)
        {
            if (cheat.Typed ? TypedCheat(cheat, pressedInputs) : HeldCheat(cheat))
            {
                RunCheat(cheat, language);
                break;
            }
        }

        //
        // OPEN UP DEBUG KEYS
        //
        if (inputManager.IsKeyDown(ScanCodes.BackSpace) && inputManager.IsKeyDown(ScanCodes.LShift) && inputManager.IsKeyDown(ScanCodes.Alt))
        {
            audio.StopAll();

            draw.Message("Cheat commands are\nnow available!\nPress ` for the console.", GameConstants.MaxY);
            inputManager.ClearKeysDown();
            inputManager.Ack();

            hooks.DrawPlayBorderSides();
            session.DebugOk = 1;
            if (statusBar.StatusBar.Get("location")?.DebugText != null)
            {
                // A top bar's debug-text in the level name's place (Blake Stone): the bar afresh
                statusBar.DrawTopBar();
                statusBar.DrawLevel();
                statusBar.DrawLives();
                statusBar.DrawLocation();
            }
        }

        //
        // pause key weirdness can't be checked as a scan code
        //
        if (inputManager.IsButtonPressed(ButtonType.Pause))
            engine.SetPaused(true);
        if (engine.IsPaused())
        {
            // game-info pause: Blake Stone's message box, its sound effects paused too
            var pause = engine.GetGameInfo().Pause;
            int lastoffs = music.StopMusic();
            if (pause?.Sounds == true)
                audio.PauseSounds(true);
            if (!string.IsNullOrEmpty(pause?.Message) && hooks.ShowPauseMessage != null)
                hooks.ShowPauseMessage(pause.Message.ToLanguageText(language), pause.Font);
            else
            {
                graphics.DrawPic("paused", 16 * 8, 80 - 2 * 8);
                video.Update();
            }
            inputManager.Ack();
            engine.SetPaused(false);
            if (pause?.Sounds == true)
                audio.PauseSounds(false);
            music.ContinueMusic(lastoffs);
            inputManager.CenterMouse();
            frame.LastTimeCount = (int)GameEngineManager.GetTimeCount();
            return;
        }
        if (scan == ScanCodes.F10 ||
            scan == ScanCodes.F9 || scan == ScanCodes.F7 || scan == ScanCodes.F8)     // pop up quit dialog
        {
            automap.Close();
            audio.StopAll();
            hooks.ControlPanel(scan);

            hooks.DrawPlayBorderSides();

            inputManager.ClearKeysDown();
            return;
        }

        if ((scan >= ScanCodes.F1 && scan <= ScanCodes.F9) || scan == ScanCodes.Escape || inputManager.IsButtonPressed(ButtonType.Esc))
        {
            int lastoffs = music.StopMusic();
            automap.Close();
            audio.StopAll();
            video.FadeOut();

            hooks.ControlPanel(inputManager.IsButtonPressed(ButtonType.Esc) ? ScanCodes.Escape : scan);

            inputManager.ClearKeysDown();
            video.FadeOut();
            if (settings.ViewSize != 21)
                hooks.DrawPlayScreen();
            if (!session.GameChosen && !session.LoadedGame)
                music.ContinueMusic(lastoffs);
            if (session.LoadedGame)
                session.PlayState = PlayState.Abort;
            frame.LastTimeCount = (int)GameEngineManager.GetTimeCount();
            inputManager.CenterMouse();
            return;
        }
    }
}
