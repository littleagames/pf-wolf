using PFWolf.Scripting;

namespace PFWolf.Tests;

public class GameScriptsTests
{
    private GameSession _session = null!;
    private ConsoleManager _console = null!;
    private GameScripts _scripts = null!;

    [SetUp]
    public void MakeScripts()
    {
        _session = new GameSession();
        _console = new ConsoleManager();
        _scripts = new GameScripts(null!, null!, null!, null!, _console, null, null!, _session, (_, _) => { });
    }

    // The lua command makes the Lua state; a script then loads into it as one would at startup
    private ScriptHost Host()
    {
        _scripts.LuaCommand(["x = 1"]);
        return _scripts.Scripts!;
    }

    private List<string> Printed() => [.. _console.Scrollback];

    [Test]
    public void The_Game_Table_Reads_The_Game_Being_Played()
    {
        // Arrange
        var host = Host();
        _session.GameState.TimeCount = 1234;
        _session.GameState.MapOn = "MAP07";
        _session.GameState.Difficulty = 2;
        _session.Tics = 3;

        // Act
        host.Execute("print(game.time(), game.map(), game.skill(), game.tics())");

        // Assert
        Assert.That(Printed(), Has.Some.EqualTo("1234\tMAP07\t2\t3"));
    }

    [Test]
    public void Game_Random_Stays_In_Its_Range_And_Comes_From_The_Games_Numbers()
    {
        // Arrange
        var host = Host();
        int start = _session.Random.RndIndex;

        // Act
        host.Execute("for i = 1, 200 do local n = game.random(3, 5) if n < 3 or n > 5 then print('out', n) end end print('done')");

        // Assert
        Assert.That(Printed(), Has.None.StartsWith("out"));
        Assert.That(Printed(), Has.Some.EqualTo("done"));
        Assert.That(_session.Random.RndIndex, Is.Not.EqualTo(start));      // the game's own numbers moved on
    }

    [Test]
    public void A_Level_Hook_Added_As_A_Script_Loads_Runs_With_The_Reason_And_Map()
    {
        // Arrange
        var host = Host();
        host.Load("game.onlevel(function(reason, map) print('level', reason, map) end)", "test.lua");
        _session.GameState.MapOn = "MAP02";

        // Act
        _scripts.RunLevelHooks("restarted");

        // Assert
        Assert.That(Printed(), Has.Some.EqualTo("level\trestarted\tMAP02"));
    }

    [Test]
    public void A_Save_Hook_Takes_A_Life_And_Refuses_With_None_Left()
    {
        // Arrange: a save costs a life, an autosave's refused without a word
        var host = Host();
        host.Load("""
            game.onsave(function(player, kind)
              if kind == "autosave" then return false end
              if player.lives == 0 then return "No more saves" end
              player.lives = player.lives - 1
            end)
            """, "test.lua");
        var player = new Entities.Actors.PlayerPawn { State = _session.PlayerState };
        _session.PlayerState.Lives = 1;

        // Act / Assert
        Assert.That(_scripts.RunSaveHooks(player, "autosave"), Is.EqualTo(""));
        Assert.That(_session.PlayerState.Lives, Is.EqualTo(1));
        Assert.That(_scripts.RunSaveHooks(player, "save"), Is.Null);
        Assert.That(_session.PlayerState.Lives, Is.EqualTo(0));
        Assert.That(_scripts.RunSaveHooks(player, "quicksave"), Is.EqualTo("No more saves"));
        Assert.That(_session.PlayerState.Lives, Is.EqualTo(0));
    }

    [Test]
    public void With_No_Save_Hook_The_Game_Is_Saved()
    {
        // Act / Assert
        Assert.That(_scripts.RunSaveHooks(new Entities.Actors.PlayerPawn { State = _session.PlayerState }, "save"), Is.Null);
    }

    [Test]
    public void A_Script_Can_Raise_An_Actor()
    {
        // Arrange
        var host = Host();
        var lamp = new Entities.Actors.Monster { Name = "Lamp" };
        host.Globals["lamp"] = LuaActor.Of(lamp);

        // Act
        host.Execute("lamp.z = 24.5 print(lamp.z)");

        // Assert
        Assert.That(lamp.Z, Is.EqualTo(24.5));
        Assert.That(Printed(), Has.Some.EqualTo("24.5"));
    }

    [TestCase(270, ObjDir.South, 270)]
    [TestCase(0, ObjDir.East, 0)]
    [TestCase(-90, ObjDir.South, 270)]
    [TestCase(450, ObjDir.North, 90)]
    [TestCase(22, ObjDir.East, 0)]              // the nearest of the eight ways
    [TestCase(23, ObjDir.NorthEast, 45)]
    [TestCase(338, ObjDir.East, 0)]
    public void A_Script_Turns_A_Standing_Enemy(int angle, object dir, int read)
    {
        // Arrange
        var host = Host();
        var guard = new Entities.Actors.Monster { Name = "Guard", Dir = ObjDir.North };
        host.Globals["guard"] = LuaActor.Of(guard);

        // Act
        host.Execute($"guard.angle = {angle} print('angle', guard.angle)");

        // Assert
        Assert.That(guard.Dir, Is.EqualTo(dir));
        Assert.That(Printed(), Has.Some.EqualTo($"angle\t{read}"));
    }

    [TestCase(0x8000)]      // half way to the next tile
    [TestCase(-3)]          // waiting for door 2 to open
    public void An_Enemy_On_Its_Way_Keeps_It_When_A_Script_Sets_Its_Angle(int distance)
    {
        var host = Host();
        var guard = new Entities.Actors.Monster { Name = "Guard", Dir = ObjDir.North, Distance = distance };
        host.Globals["guard"] = LuaActor.Of(guard);

        host.Execute("guard.angle = 270 print('angle', guard.angle)");

        Assert.That((guard.Dir, guard.Distance), Is.EqualTo((ObjDir.North, distance)));
        Assert.That(Printed(), Has.Some.EqualTo("angle\t90"));
    }

    [Test]
    public void A_Projectile_Keeps_The_Very_Angle_A_Script_Sets()
    {
        var host = Host();
        var orb = new Entities.Actors.Monster { Name = "Orb", Dir = ObjDir.NoDir, Flags = ["PROJECTILE"] };
        host.Globals["orb"] = LuaActor.Of(orb);

        host.Execute("orb.angle = 17 print('angle', orb.angle)");

        Assert.That((orb.Dir, (int)orb.Angle), Is.EqualTo((ObjDir.NoDir, 17)));
        Assert.That(Printed(), Has.Some.EqualTo("angle\t17"));
    }

    [Test]
    public void A_Script_Sets_And_Stops_The_Ambient_Loop()
    {
        // Arrange: paused, so no sound is looked up whether or not there's an audio device
        var audio = new AudioManager(new Lazy<AssetManager>(() => null!), _session);
        audio.SetPaused(true);
        _scripts = new GameScripts(null!, null!, audio, null!, _console, null, null!, _session, (_, _) => { });
        var host = Host();

        // Act / Assert
        host.Execute("game.ambient('ambient/rain_quiet')");
        Assert.That(audio.Ambient, Is.EqualTo("ambient/rain_quiet"));
        host.Execute("game.ambient(nil)");
        Assert.That(audio.Ambient, Is.Null);
    }

    [Test]
    public void A_Script_Reads_A_Level_Objective()
    {
        // Arrange: a map with 2 of 5 sabotage targets done
        var map = new MapManager(new Lazy<AssetManager>(() => null!), null!, _session, null);
        map.ObjectiveCounts["sabotage"] = new ObjectiveCount { Done = 2, Total = 5 };
        _scripts = new GameScripts(null!, map, null!, null!, _console, null, null!, _session, (_, _) => { });
        var host = Host();

        // Act
        host.Execute("print(game.objective('Sabotage')) print(game.objective('intel'))");

        // Assert
        Assert.That(Printed(), Has.Some.EqualTo("2\t5"));
        Assert.That(Printed(), Has.Some.EqualTo("0\t0"));
    }

    // A map with nothing on it, the scripts reading it
    private (MapManager Map, ScriptHost Host) MarkerScripts()
    {
        var map = new MapManager(new Lazy<AssetManager>(() => null!), null!, _session, null);
        _scripts = new GameScripts(null!, map, null!, null!, _console, null, null!, _session, (_, _) => { });
        return (map, Host());
    }

    [Test]
    public void A_Script_Marks_A_Tile_And_An_Actor_In_The_Order_Set()
    {
        // Arrange: a boss for the script to follow
        var (map, host) = MarkerScripts();
        var boss = new Entities.Actors.Monster { Name = "Boss", X = 0x45000, Y = 0x23000, Hitpoints = 100 };
        map.GetActors().AddLast(boss);
        host.Globals["boss"] = Scripting.LuaActor.Of(boss);

        // Act
        host.Execute("game.marker('door', 5, 6, 'Way out', 'Lime') game.marker('boss', boss, 'Boss', 'red')");

        // Assert
        Assert.That(_scripts.Markers(), Is.EqualTo(new[]
        {
            ObjectiveMarker.OnTile((5, 6), "Way out", -1, color: "Lime"),
            new ObjectiveMarker(0x45000, 0x23000, "Boss", 0),
        }));
    }

    [Test]
    public void Setting_A_Marker_Again_Moves_It_And_Clearing_Takes_It_Away()
    {
        var (_, host) = MarkerScripts();
        host.Execute("game.marker('a', 1, 1, 'A') game.marker('b', 2, 2, 'B') game.marker('a', 9, 9.7, 'A2', 'blue')");
        Assert.That(_scripts.Markers(), Is.EqualTo(new[]
        {
            ObjectiveMarker.OnTile((9, 9), "A2", 1),
            ObjectiveMarker.OnTile((2, 2), "B", -1),
        }), "moved in its place; a part tile is the tile");

        host.Execute("game.clearmarker('a')");
        Assert.That(_scripts.Markers().Select(m => m.Label), Is.EqualTo(new[] { "B" }));
        host.Execute("game.clearmarker()");
        Assert.That(_scripts.Markers(), Is.Empty);
    }

    [Test]
    public void A_Marker_Lasts_For_Its_Level_And_One_On_An_Actor_For_Its_Life()
    {
        // Arrange
        var (map, host) = MarkerScripts();
        var guard = new Entities.Actors.Monster { Name = "Guard", Hitpoints = 25 };
        var key = new Entities.Actors.Monster { Name = "Key", Hitpoints = 1 };
        var documents = new Entities.Actors.CustomInventory { Name = "Documents" };
        foreach (var actor in new Entities.Actors.Actor[] { guard, key, documents })
            map.GetActors().AddLast(actor);
        host.Globals["guard"] = Scripting.LuaActor.Of(guard);
        host.Globals["key"] = Scripting.LuaActor.Of(key);
        host.Globals["documents"] = Scripting.LuaActor.Of(documents);
        host.Execute("game.marker('guard', guard, 'G') game.marker('key', key, 'K') game.marker('docs', documents, 'D') game.marker('spot', 3, 3, 'S')");
        Assert.That(_scripts.Markers().Select(m => m.Label), Is.EqualTo(new[] { "G", "K", "D", "S" }));

        // Act / Assert: one dies, one's taken away, one's picked up (off the list); then a new level
        guard.Hitpoints = 0;
        key.IsRemoved = true;
        map.RemoveActor(documents);
        Assert.That(_scripts.Markers().Select(m => m.Label), Is.EqualTo(new[] { "S" }));
        map.LevelSerial++;
        Assert.That(_scripts.Markers(), Is.Empty);
    }

    [Test]
    public void A_Marker_Off_The_Map_Is_An_Error()
    {
        var (_, host) = MarkerScripts();
        Assert.That(host.Execute("game.marker('x', 99, 2, 'X')"), Does.Contain("isn't a tile on the map"));
    }

    [TestCase(null, -1, null)]
    [TestCase("red", 0, null)]
    [TestCase(" Blue ", 1, null)]
    [TestCase("#FC00FC", -1, "#FC00FC")]
    [TestCase("Lime", -1, "Lime")]
    public void A_Markers_Color_Is_A_Teams_Look_Or_Its_Own(string? color, int team, string? own)
    {
        Assert.That(GameScripts.MarkerColor(color), Is.EqualTo((team, own)));
    }

    [Test]
    public void A_Tick_Hook_Is_Given_The_Tics()
    {
        // Arrange
        var host = Host();
        host.Load("game.ontick(function(tics) print('tick', tics) end)", "test.lua");
        _session.Tics = 2;

        // Act
        _scripts.RunTickHooks();

        // Assert
        Assert.That(Printed(), Has.Some.EqualTo("tick\t2"));
    }

    [Test]
    public void A_Hook_That_Keeps_Failing_Is_Switched_Off()
    {
        // Arrange
        var host = Host();
        host.Load("game.ontick(function(tics) error('broken') end)", "test.lua");

        // Act
        for (int i = 0; i < 5; i++)
            _scripts.RunTickHooks();

        // Assert
        Assert.That(Printed().Count(line => line.Contains("switched off")), Is.EqualTo(1));
    }

    [Test]
    public void Damage_Hooks_Pass_The_Amount_On_And_Nil_Keeps_It()
    {
        // Arrange: one halves what it's given, the next only looks, the last adds 1
        var host = Host();
        host.Load("""
            game.ondamage(function(victim, amount, attacker, type) return amount / 2 end)
            game.ondamage(function(victim, amount, attacker, type) print('saw', victim.name, amount, attacker.name, type) end)
            game.ondamage(function(victim, amount) return amount + 1 end)
            """, "test.lua");
        var guard = new Entities.Actors.Monster { Name = "Guard" };
        var player = new Entities.Actors.PlayerPawn { Name = "Player" };

        // Act
        int amount = _scripts.RunDamageHooks(guard, 21, player, "bullet");

        // Assert: 10.5 rounds to even, then 1 more
        Assert.That(amount, Is.EqualTo(11));
        Assert.That(Printed(), Has.Some.EqualTo("saw\tGuard\t10\tPlayer\tbullet"));
    }

    [Test]
    public void A_Damage_Hook_Cant_Make_It_Negative()
    {
        var host = Host();
        host.Load("game.ondamage(function(victim, amount) return -50 end)", "test.lua");
        Assert.That(_scripts.RunDamageHooks(new Entities.Actors.Monster { Name = "Guard" }, 10, null, null), Is.Zero);
    }

    [Test]
    public void Without_Hooks_The_Damage_And_Pickups_Are_As_They_Were()
    {
        Host();
        var item = new Entities.Actors.Monster { Name = "Clip" };
        Assert.That(_scripts.RunDamageHooks(item, 7, null, null), Is.EqualTo(7));
        Assert.That(_scripts.RunTryPickupHooks(item, item), Is.True);
        Assert.That(_scripts.RunUseHooks(item, 1, 2, ControlDir.North), Is.False);
    }

    [Test]
    public void A_Pickup_Refused_Stops_The_Asking_And_Nil_Lets_It_Be_Taken()
    {
        // Arrange
        var host = Host();
        host.Load("""
            game.ontrypickup(function(player, item) print('first', item.name) end)
            game.ontrypickup(function(player, item) return item.name ~= 'Medikit' end)
            game.ontrypickup(function(player, item) print('last', item.name) end)
            """, "test.lua");
        var player = new Entities.Actors.PlayerPawn { Name = "Player" };

        // Act / Assert
        Assert.That(_scripts.RunTryPickupHooks(player, new Entities.Actors.Monster { Name = "Medikit" }), Is.False);
        Assert.That(Printed(), Has.None.EqualTo("last\tMedikit"));
        Assert.That(_scripts.RunTryPickupHooks(player, new Entities.Actors.Monster { Name = "Clip" }), Is.True);
        Assert.That(Printed(), Has.Some.EqualTo("last\tClip"));
    }

    [Test]
    public void A_Use_Hook_That_Uses_The_Tile_Stops_The_Rest()
    {
        // Arrange
        var host = Host();
        host.Load("""
            game.onuse(function(player, x, y, dir) print('use', x, y, dir) return x == 5 end)
            game.onuse(function(player, x, y, dir) print('second', x) end)
            """, "test.lua");
        var player = new Entities.Actors.PlayerPawn { Name = "Player" };

        // Act / Assert
        Assert.That(_scripts.RunUseHooks(player, 5, 9, ControlDir.East), Is.True);
        Assert.That(Printed(), Has.Some.EqualTo("use\t5\t9\teast").And.None.EqualTo("second\t5"));
        Assert.That(_scripts.RunUseHooks(player, 6, 9, ControlDir.West), Is.False);
        Assert.That(Printed(), Has.Some.EqualTo("second\t6"));
    }

    [Test]
    public void The_Telling_Hooks_Get_Their_Arguments()
    {
        // Arrange
        var host = Host();
        host.Load("""
            game.onkill(function(victim, killer, type) print('kill', victim.name, killer and killer.name, type) end)
            game.onpickup(function(player, item, amount) print('pickup', item.name, amount) end)
            game.onsecret(function(player, x, y) print('secret', player.name, x, y) end)
            game.onplayerdeath(function(player, killer) print('died', player.name, killer) end)
            game.onsight(function(monster, target) print('sight', monster.name, target.name) end)
            game.onspawn(function(player, reason) print('spawn', player.name, reason) end)
            """, "test.lua");
        var guard = new Entities.Actors.Monster { Name = "Guard" };
        var player = new Entities.Actors.PlayerPawn { Name = "Player" };

        // Act
        _scripts.RunKillHooks(guard, player, null);
        _scripts.RunPickupHooks(player, new Entities.Actors.Monster { Name = "Key" }, null);
        _scripts.RunSecretHooks(player, 3, 4);
        _scripts.RunPlayerDeathHooks(player, null);
        _scripts.RunSightHooks(guard, player);
        _scripts.RunSpawnHooks(player, "respawn");

        // Assert
        Assert.That(Printed(), Is.SupersetOf(new[]
        {
            "kill\tGuard\tPlayer\tnil", "pickup\tKey\tnil", "secret\tPlayer\t3\t4", "died\tPlayer\tnil", "sight\tGuard\tPlayer", "spawn\tPlayer\trespawn",
        }));
    }

    [Test]
    public void Each_Player_Is_Spawned_Before_The_Level_Hooks_But_Not_In_A_Loaded_Game()
    {
        // Arrange: a level with the player on it
        var map = new MapManager(new Lazy<AssetManager>(() => null!), null!, _session, null);
        _session.Players.Add(new Entities.PlayerState());
        _session.Players[0].Pawn = new Entities.Actors.PlayerPawn { Name = "Player", State = _session.Players[0] };
        _scripts = new GameScripts(null!, map, null!, null!, _console, null, null!, _session, (_, _) => { });
        var host = Host();
        host.Load("""
            game.onlevel(function(reason) print('level', reason) end)
            game.onspawn(function(player, reason) print('spawn', player.name, reason) end)
            """, "test.lua");

        // Act
        _scripts.RunLevelHooks("new");
        _scripts.RunLevelHooks("loaded");

        // Assert
        Assert.That(Printed().Where(line => line.StartsWith("spawn") || line.StartsWith("level")),
            Is.EqualTo(new[] { "spawn\tPlayer\tnew", "level\tnew", "level\tloaded" }));
    }

    [Test]
    public void A_Hook_On_This_Machine_Alone_Cant_Change_The_Game()
    {
        // Arrange
        var host = Host();
        host.Load("""
            game.onhud(function() local n = game.random() end)
            game.ontick(function() print('tick', game.random() >= 0) end)
            """, "test.lua");
        int start = _session.Random.RndIndex;

        // Act
        _scripts.RunHudHooks();
        int afterHud = _session.Random.RndIndex;
        _scripts.RunTickHooks();

        // Assert: refused there, and fine again in a hook every machine runs
        Assert.That(Printed(), Has.Some.Contains("game.random changes the game, which game.onhud mustn't"));
        Assert.That(afterHud, Is.EqualTo(start));
        Assert.That(Printed(), Has.Some.EqualTo("tick\ttrue"));
    }

    [Test]
    public void A_Hud_Hook_Draws_From_The_Views_Top_Left_And_Nowhere_Else_Can()
    {
        // Arrange: the view at 10,20, 300 by 150
        var drawn = new List<string>();
        _scripts = new GameScripts(null!, null!, null!, null!, _console, null, null!, _session, (_, _) => { })
        {
            DrawText = (text, x, y, font, color) => drawn.Add($"{text} {x},{y} {font} {color}"),
            DrawPic = (name, x, y) => drawn.Add($"{name} {x},{y}"),
            ViewRect = () => (10, 20, 300, 150),
        };
        var host = Host();
        host.Load("""
            game.onhud(function()
              local w, h = game.viewsize()
              game.drawtext('score', 5, 6)
              game.drawpic('FACE', w - 24, h - 24)
              game.drawtext('big', 0, 0, 'BigFont', 'Red')
            end)
            """, "test.lua");

        // Act
        _scripts.RunHudHooks();
        var outside = host.Execute("game.drawtext('no', 0, 0)");

        // Assert
        Assert.That(drawn, Is.EqualTo(new[] { "score 15,26  ", "FACE 286,146", "big 10,20 BigFont Red" }));
        Assert.That(outside, Does.Contain("only draws in a game.onhud hook"));
    }

    [Test]
    public void The_Levels_Song_Is_The_Scripts_Choice_Until_The_Next_Level()
    {
        // Arrange
        var played = new List<string?>();
        _scripts = new GameScripts(null!, null!, null!, null!, _console, null, null!, _session, (_, _) => { }) { PlayMusic = played.Add };
        var host = Host();
        host.Load("game.onmusic(function(map, song) if song == 'WONDERIN' then return 'SEARCHN' end end)", "test.lua");

        // Act / Assert: the hook's swap, then game.music's song over it, then the level's again
        Assert.That(_scripts.ChooseSong("WONDERIN"), Is.EqualTo("SEARCHN"));
        Assert.That(_scripts.ChooseSong("GETTHEM"), Is.EqualTo("GETTHEM"));
        host.Execute("game.music('POW')");
        Assert.That(_scripts.ChooseSong("WONDERIN"), Is.EqualTo("POW"));
        Assert.That(played, Is.EqualTo(new[] { "POW" }));
        _scripts.RunLevelHooks("new");
        Assert.That(_scripts.ChooseSong("WONDERIN"), Is.EqualTo("SEARCHN"));
    }

    [Test]
    public void The_First_Tally_Text_Is_Shown()
    {
        var host = Host();
        host.Load("""
            game.ontally(function(map, result) if result.kills == 0 then return nil end end)
            game.ontally(function(map, result) return map .. ': ' .. result.kills .. ' down' end)
            game.ontally(function() return 'never' end)
            """, "test.lua");
        Assert.That(_scripts.RunTallyHooks("MAP01", new LevelResult { Kills = 7 }, "exit"), Is.EqualTo("MAP01: 7 down"));
    }

    [Test]
    public void Time_Up_Seen_To_By_A_Script_Stays_Seen_To_For_The_Level()
    {
        // Arrange
        var host = Host();
        host.Load("asked = 0 game.ontimeup(function() asked = asked + 1 return true end)", "test.lua");

        // Act / Assert
        Assert.That(_scripts.RunTimeUpHooks(), Is.True);
        Assert.That(_scripts.RunTimeUpHooks(), Is.True);
        Assert.That(host.Globals["asked"].Read<double>(), Is.EqualTo(1));
    }

    [Test]
    public void A_Script_Command_Runs_With_Its_Words_And_The_Games_Own_Wins()
    {
        // Arrange: the game has a command "dup" already
        _console.Register(new ConsoleCommand("dup", "the game's", "dup", _ => _console.Print("game's dup")));
        var host = Host();
        host.Load("""
            game.command('hello', 'Says hello', function(n, who) print('hello', n + 1, who) end)
            game.command('dup', 'a clash', function() print('script dup') end)
            """, "test.lua");

        // Act
        _scripts.RegisterCommands();
        _console.Execute("hello 41 world");
        _console.Execute("dup");

        // Assert
        Assert.That(Printed(), Has.Some.EqualTo("hello\t42\tworld"));
        Assert.That(Printed(), Has.Some.EqualTo("game's dup").And.None.EqualTo("script dup"));
        Assert.That(_console.TryGetCommand("hello", out var command) && command.Group == "Script commands", Is.True);
    }

    [Test]
    public void Actors_Are_Told_As_The_Level_Starts_And_At_The_End_Of_The_Tic_They_Came_In()
    {
        // Arrange: a level with a guard on it
        var map = new MapManager(new Lazy<AssetManager>(() => null!), null!, _session, null);
        map.GetActors().AddLast(new Entities.Actors.Monster { Name = "Guard" });
        _scripts = new GameScripts(null!, map, null!, null!, _console, null, null!, _session, (_, _) => { });
        var host = Host();
        host.Load("game.onactorspawn(function(actor) print('spawn', actor.name) end)", "test.lua");
        var early = new Entities.Actors.Monster { Name = "Early" };
        _scripts.ActorAdded(early);         // before the level's started: told with its own, if at all

        // Act
        _scripts.RunLevelHooks("new");
        var rocket = new Entities.Actors.Monster { Name = "Rocket" };
        _scripts.ActorAdded(rocket);
        var toldBeforeTic = Printed().Count(line => line == "spawn\tRocket");
        _scripts.RunTickHooks();

        // Assert
        Assert.That(Printed(), Has.Some.EqualTo("spawn\tGuard").And.None.EqualTo("spawn\tEarly"));
        Assert.That(toldBeforeTic, Is.Zero);
        Assert.That(Printed().Count(line => line == "spawn\tRocket"), Is.EqualTo(1));
    }

    [Test]
    public void A_Chase_Direction_Hook_Gives_The_First_Way_And_A_Bad_One_Is_Told_Once()
    {
        // Arrange: the first hook gives a way only while chasing, the second a name that isn't one
        var host = Host();
        host.Load("""
            game.onchasedir(function(monster, target, mode) if mode == 'chase' then return 'NorthEast' end end)
            game.onchasedir(function(monster, target, mode) return 'sideways' end)
            """, "test.lua");
        var guard = new Entities.Actors.Monster { Name = "Guard" };

        // Act / Assert
        Assert.That(_scripts.HasChaseDirHooks, Is.True);
        Assert.That(_scripts.RunChaseDirHooks(guard, null, "chase"), Is.EqualTo(ObjDir.NorthEast));
        Assert.That(_scripts.RunChaseDirHooks(guard, null, "dodge"), Is.Null);
        Assert.That(_scripts.RunChaseDirHooks(guard, null, "dodge"), Is.Null);
        Assert.That(Printed().Count(line => line.Contains("\"sideways\", which isn't a way")), Is.EqualTo(1));
    }

    [Test]
    public void The_Scripts_Command_Says_When_None_Are_Loaded()
    {
        _scripts.ScriptsCommand([]);
        Assert.That(Printed(), Has.Some.Contains("No scripts are loaded"));
    }
}
