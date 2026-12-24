using SDL2;
using System.Text;
using PFWolf.Assets;
using PFWolf.Assets.Sounds;
using PFWolf.Configuration;
using PFWolf.Enums;
using PFWolf.Loaders;
using static PFWolf.Commands.ConsoleArgs;

namespace PFWolf;

internal static partial class GameHost
{
    /// <summary>
    /// Registers the in-game console's commands: each group in Commands/ registers its own, and a few
    /// that belong to their screens or systems are registered here.
    /// </summary>
    internal static void RegisterConsoleCommands()
    {
        _consoleManager.CheatsEnabled = () => DebugOk != 0 && !NetGame;      // never with others: every machine has to play alike
        _consoleManager.PlayingWithOthers = () => NetGame;
        _consoleManager.LevelLoaded = () => MapManager.Player != null;

        // Each group's commands, for the documentation (each set before its commands register)
        void Group(string name) => _consoleManager.Group = name;

        // the console itself, binds and controls, video, messages and assets (Commands/)
        Group("The console");
        new CoreCommands(_consoleManager, GameEngineManager.GetConfigFilePath).Register();
        Register("quit", "Quits the game immediately.", "quit", _ => GameEngineManager.Quit(""));
        Group("Keys and controls");
        new BindCommands(_consoleManager, Controls, ControlSettings).Register();
        Group("Video");
        new VideoCommands(_consoleManager, _videoManager, RedrawAfterVideoChange).Register();
        Group("Messages");
        new MessageCommands(_consoleManager, HudMessageManager).Register();
        Group("Game options");
        new GameOptionCommands(_consoleManager, Settings.Options).Register();     // freelook, am_stats, autosave, weaponbob, alwaysrun, crosshair
        Group("Mods, sounds and music");
        new AssetCommands(_consoleManager, AssetManager, AudioManager, GameEngineManager).Register();
        Register("loops", "Shows the looping sounds placed on actors (actordefs loopsound, loop-sound): each voice's actor, sound, distance and level.",
            "loops", _ => _consoleManager.Print(LoopSounds.Describe()), InLevel);
        Register("reverb", "Shows the reverb heard (a zone's or the map's game-info reverb, or a script's game.reverb); with a preset (cave, sewer-pipe, none...), holds that one over the zones, as game.reverb does, until 'reverb zones' gives it back.",
            "reverb [preset|none|zones]", ReverbCommand, InLevel,
            complete: (_, i) => i == 0 ? ["none", "zones", .. Assets.Sounds.ReverbNames.All] : []);
        Register("s_reverb", "Whether sounds have the reverb of the room they're heard in (Options → Sound's Reverb): 1 on, 0 every sound dry.",
            "s_reverb [0|1]", ReverbSettingCommand, complete: Values("0", "1"));
        Register("menu", "Opens a menudefs menu by its name the next time the menu opens (at once from the title with --nowait): an engine menu as its own screen, a mod's as a CP_Menu item would. The editor's Test in game runs it.",
            "menu <name>", MenuCommand, complete: (_, i) => i == 0 ? [.. AssetManager.GetMenuNames().Order(StringComparer.OrdinalIgnoreCase)] : []);

        //
        // automap
        //
        Group("The automap");
        Register("automap", "Opens or closes the automap.", "automap", _ => ToggleAutomap(), InLevel);
        Register("am_style", "How the automap draws the level: wall textures and sprites, or flat colors.",
            "am_style [graphic|color]", AmStyleCommand, complete: Values("graphic", "color"));
        Register("am_overlay", "Whether the automap is drawn over the dimmed game view (1) or a solid backdrop (0).",
            "am_overlay [0|1]", AmOverlayCommand, complete: Values("0", "1"));
        Register("am_grid", "Whether the automap marks every tile edge with a faint grid when zoomed in.",
            "am_grid [0|1]", AmGridCommand, complete: Values("0", "1"));
        Register("am_reveal", "Shows the whole map on the automap, seen or not.", "am_reveal [0|1]", AmRevealCommand, Cheat,
            complete: Values("0", "1"));

        //
        // games with others
        //
        Group("Playing with others");
        netCommands.Register();     // net_find, net_portcheck, net_status, scoreboard (Commands/NetCommands.cs)

        //
        // cheats (the old Tab debug keys, plus a few new ones)
        //
        Group("Cheats");
        cheatCommands.Register();       // god, NoClip, give, map, exitlevel, tp, killall, diag, summon, pitch, eyeheight, hurt, PlayerClass (Commands/CheatCommands.cs)
        Group("Information and debugging");
        debugCommands.Register();       // overhead, where, count, actors, maps, fps, slowmo, vbls, fade, screenshot (Commands/DebugCommands.cs)
        Register("levelai", "Shows the level's wall outlets and warp sites (Blake Stone's): how many tics until the next comes out, whether the floor's drop has been given, and whether firing's off (Goldfire morphing).",
            "levelai", _ =>
            {
                foreach (var line in LevelAI.Describe())
                    _consoleManager.Print(line);
                _consoleManager.Print($"Player fire: {(Session.NoShots ? "off" : "on")}");
            }, Cheat | InLevel);
        Group("Factions and colors");
        factionCommands.Register();     // factions, setfaction, settranslation, translations, playercolor (Commands/FactionCommands.cs)
        Group("Changing the level");
        levelEditCommands.Register();       // WallHeight, sky, weather, fog, light(s), zone*, height, tag, patch, removewall, breakwall, flat(s) (Commands/LevelEditCommands.cs)
        Group("Particles");
        new ParticleCommands(_consoleManager, particles, Settings, Session).Register();     // r_particles, particles, particle (Commands/ParticleCommands.cs)
        Group("Players, views and game modes");
        Register("spectate", "Watches through another actor's eyes while you play on: the next or previous enemy (default next), the next of a class, or back to the player. Not saved; each level starts on the player.",
            "spectate [next|prev|player|<class>]", SpectateCommand, Cheat | InLevel,
            complete: (_, i) => i == 0 ? ["next", "prev", "player", .. SpectateCandidates().Select(a => a.Name).Distinct()] : []);
        playerCommands.Register();      // addplayer, controlplayer, GameMode (Commands/PlayerCommands.cs)

        //
        // scripts, unlocks, demos and saves
        //
        Group("Scripts");
        Register("scripts", "Lists the Lua scripts that loaded (scripts/*.lua), those left out and why, and the actions they give.", "scripts", ScriptsCommand);
        Register("lua", "Runs Lua in the scripts' state (`me` is the player). Strings take 'single quotes'; separate statements with spaces, not ;.",
            "lua <code>", LuaCommand, Cheat);
        Register("puzzle", "Opens a script's puzzle (game.puzzle) for you, to try it; its words after the name go to it as A_Puzzle's do (key=value or in order). With no name, lists the puzzles.",
            "puzzle [name] [args...]", PuzzleCommand, Cheat);
        Group("Unlocks and records");
        new Commands.UnlockCommands(_consoleManager, Unlocks, LevelRecords).Register();     // unlock, lock, records (Commands/UnlockCommands.cs)
        Group("Demos");
        demoCommands.Register();        // playdemo, demotest, recorddemo (Commands/DemoCommands.cs)
        Group("Saved games");
        saveCommands.Register();        // saves, save, load (Commands/SaveCommands.cs)
        Group("");      // anything registered later, elsewhere, isn't in one
    }

    /// <summary>
    /// Every console command, once each (aliases with it), by name: for the documentation
    /// (PFWolf.DocGen) and the tests. Off the game, it builds the managers and registers the
    /// commands the first time (the game has done both as it started); nothing is run.
    /// </summary>
    internal static IReadOnlyList<ConsoleCommand> ConsoleCommandList()
    {
        if (_consoleManager is null)
            InitServices();
        if (!_consoleManager!.Commands.Any())
            RegisterConsoleCommands();
        return [.. _consoleManager.Commands];
    }

    /// <summary>The console commands' groups, in the order they register</summary>
    internal static IReadOnlyList<string> ConsoleCommandGroups()
    {
        ConsoleCommandList();
        return [.. _consoleManager.Groups.Where(group => group.Length > 0)];
    }

    // The cheats (Commands/CheatCommands.cs)
    static CheatCommands cheatCommands = null!;     // made in InitServices

    static void GiveAllKeys() => cheatCommands.GiveAllKeys();

    // What commands act on, and how they describe it (Commands/ConsoleTargets.cs)
    static ConsoleTargets consoleTargets = null!;       // made in InitServices

    // reverb [preset|none|zones]: what's heard, or a preset held over the zones (as game.reverb), or given back
    static void ReverbCommand(string[] args)
    {
        if (args.Length > 0)
        {
            if (args[0].Equals("zones", StringComparison.OrdinalIgnoreCase))
                ZoneReverb.SetScriptReverb(null, ZoneReverb.DefaultFade);
            else if (Assets.Sounds.ReverbNames.IsNone(args[0]) || Assets.Sounds.ReverbNames.Find(args[0]) != null)
                ZoneReverb.SetScriptReverb(args[0], ZoneReverb.DefaultFade);
            else
            {
                _consoleManager.Print($"There's no reverb {args[0]} (Tab lists them)");
                return;
            }
        }
        _consoleManager.Print(AudioManager.DescribeReverb()
            + (ZoneReverb.ScriptHolds ? " (held over the zones: 'reverb zones' gives it back)" : ""));
    }

    // s_reverb [0|1]: Options → Sound's Reverb
    static void ReverbSettingCommand(string[] args)
    {
        if (args.Length > 0)
            AudioManager.ReverbEnabled = ParseBool(args[0]);
        _consoleManager.Print($"s_reverb is {(AudioManager.ReverbEnabled ? 1 : 0)}");
    }

    static void Register(string name, string help, string usage, Action<string[]> run,
        ConsoleCommandFlags flags = ConsoleCommandFlags.None, string[]? aliases = null, ConsoleCompleter? complete = null) =>
        _consoleManager.Register(name, help, usage, run, flags, aliases, complete);

    /// <summary>The play screen round the view, drawn again after a video mode change blanks it</summary>
    static void RedrawAfterVideoChange()
    {
        if (MapManager.Player != null && ViewSize != 21)
            DrawPlayScreen();
    }
}
