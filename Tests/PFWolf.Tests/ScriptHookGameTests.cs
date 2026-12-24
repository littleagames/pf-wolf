using PFWolf.Editor.Editing;
using PFWolf.Loaders;
using static PFWolf.Tests.HeadlessGame;

namespace PFWolf.Tests;

/// <summary>
/// The scripts' event hooks in play (Wolf3D): a mod puts a one-room arena in place of MAP01, a
/// scripted demo plays it, and a script prints each hook as the game calls it. Needs Wolf3D's
/// data files, as DemoRegressionTests does.
/// </summary>
[Category("GameData")]
public class ScriptHookGameTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-hooks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workFolder);
        HeadlessGame.PrepareFolder(_workFolder, "wolf3d");
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            Directory.Delete(_workFolder, recursive: true);
        }
        catch (IOException)
        {
            // The game may still be letting go of a file; it's only a temp folder
        }
    }

    private const int PlayerFacingEast = 20, GuardFacingEast = 108, GuardFacingWest = 110, ToughGuardFacingWest = 500,
        WaitingGuardFacingEast = 501, BlindGuardFacingEast = 502, SleepingGuardFacingWest = 503, PlayerFacingWest = 22, SpawnSpot = 504;

    // Prints each hook as it's called, and the player's health each second
    private const string HookScript = """
        local function who(a) return a and a.name or "nil" end
        game.onspawn(function(player, reason) print("HOOK spawn " .. who(player) .. " " .. reason) end)
        game.onsight(function(monster, target) print("HOOK sight " .. who(monster) .. " " .. who(target)) end)
        game.ondamage(function(victim, amount, attacker, type)
          print("HOOK damage " .. who(victim) .. " " .. amount .. " " .. who(attacker))
          if victim.isplayer then return 0 end
        end)
        game.onkill(function(victim, killer, type) print("HOOK kill " .. who(victim) .. " " .. who(killer)) end)
        game.onplayerdeath(function(player, killer) print("HOOK playerdeath " .. who(killer)) end)
        local due = 0
        game.ontick(function()
          if game.time() < due then return end
          due = game.time() + 70
          print("HEALTH " .. game.players()[1].health)
        end)
        """;

    [Test]
    public void The_Hooks_Follow_A_Fight_With_A_Guard()
    {
        // Arrange: the player at the west end facing a guard five tiles east; they shoot it
        var mod = WriteArena((11, PlayerFacingEast), (16, GuardFacingWest));
        var steps = new[] { new DemoStep(0, 0, 0, 20) }
            .Concat(Enumerable.Range(0, 8).SelectMany(_ => new[] { new DemoStep(Attack, 0, 0, 10), new DemoStep(0, 0, 0, 20) }))
            .Append(new DemoStep(0, 0, 0, 140)).ToArray();

        // Act
        var hooks = Play(mod, steps);

        // Assert: in the order they happened
        Assert.That(hooks[0], Is.EqualTo("HOOK spawn Player new"));
        Assert.That(hooks, Has.Some.EqualTo("HOOK sight Guard Player"));
        Assert.That(hooks, Has.Some.Matches<string>(line => line!.StartsWith("HOOK damage Guard ") && line.EndsWith(" Player")));
        Assert.That(hooks, Has.Some.EqualTo("HOOK kill Guard Player"));
        Assert.That(hooks.IndexOf("HOOK kill Guard Player"), Is.GreaterThan(hooks.FindIndex(line => line.StartsWith("HOOK damage Guard"))));
        Assert.That(hooks, Has.None.StartsWith("HOOK playerdeath"));
    }

    [Test]
    public void A_Damage_Hook_Of_Nothing_Keeps_The_Player_Unhurt()
    {
        // Arrange: a guard too tough to die facing the player, who stands there for ten seconds
        var mod = WriteArena((11, PlayerFacingEast), (15, ToughGuardFacingWest));

        // Act
        var lines = Play(mod, new DemoStep(0, 0, 0, 700));

        // Assert: shot at, and never hurt
        Assert.That(lines, Has.Some.Matches<string>(line => line!.StartsWith("HOOK damage Player ") && line.EndsWith(" ToughGuard")));
        Assert.That(lines.Where(line => line.StartsWith("HEALTH ")), Has.All.EqualTo("HEALTH 100"));
    }

    // Refuses every shot, and prints the guard told as the level starts, steps, hits and the HUD drawn
    private const string RefusingScript = """
        local function who(a) return a and a.name or "nil" end
        game.onactorspawn(function(actor) if actor.name == "Guard" then print("HOOK actorspawn Guard") end end)
        game.onfire(function(player, weapon) print("HOOK fire " .. who(player) .. " " .. weapon) return false end)
        game.ondamage(function(victim, amount, attacker)
          print("HOOK damage " .. who(victim))
          if victim.isplayer then return 0 end
        end)
        game.onenter(function(actor, x, y) if actor.isplayer then print("HOOK enter " .. x .. " " .. y) end end)
        local shown = false
        game.onhud(function()
          local w, h = game.viewsize()
          game.drawtext("hud", 2, 2)
          if not shown then print("HOOK hud " .. w .. "x" .. h) shown = true end
        end)
        """;

    [Test]
    public void Shots_A_Script_Refuses_Never_Hit_And_The_Level_Is_Told_What_Moves()
    {
        // Arrange: the player facing a guard five tiles east; they walk up to it, then try to shoot it
        var mod = WriteArena(RefusingScript, (11, PlayerFacingEast), (16, GuardFacingWest));
        var steps = new[] { new DemoStep(0, 0, -35, 40), new DemoStep(0, 0, 0, 20) }
            .Concat(Enumerable.Range(0, 6).SelectMany(_ => new[] { new DemoStep(Attack, 0, 0, 10), new DemoStep(0, 0, 0, 20) }))
            .Append(new DemoStep(0, 0, 0, 70)).ToArray();

        // Act
        var lines = Play(mod, steps);

        // Assert
        Assert.That(lines, Has.Some.EqualTo("HOOK actorspawn Guard"));
        Assert.That(lines, Has.Some.StartsWith("HOOK fire Player "));
        Assert.That(lines, Has.None.EqualTo("HOOK damage Guard"));
        Assert.That(lines, Has.Some.StartsWith("HOOK enter 12 32"));
        Assert.That(lines, Has.Some.StartsWith("HOOK hud "));
    }

    // Turns the guard round three seconds in, once, and prints its angle as it's set and on later tics
    private const string TurnScript = """
        game.onsight(function(monster) print("HOOK sight " .. monster.name .. " " .. (game.time() >= 210 and "turned" or "early")) end)
        game.ondamage(function(victim) if victim.isplayer then return 0 end end)
        local turned, after = false, 0
        game.ontick(function()
          local guard = game.actors("Guard")[1]
          if turned then
            after = after + 1
            if after <= 2 then print("HOOK later " .. guard.angle .. " " .. guard.state) end
            return
          end
          if game.time() < 210 then return end
          turned = true
          print("HOOK before " .. guard.angle .. " " .. guard.state)
          guard.angle = TURN
          print("HOOK set " .. guard.angle)
        end)
        """;

    [TestCase(180, 180, true)]      // round to the player
    [TestCase(10, 0, false)]        // the nearest way is east: its back still to them (not a diagonal, which sees all round in a demo)
    public void A_Standing_Guard_Turned_Round_By_A_Script_Faces_And_Sees_That_Way(int angle, int faces, bool sees)
    {
        // Arrange: the player west of a guard with its back to them, who never sees them till it's turned
        var mod = WriteArena(TurnScript.Replace("TURN", angle.ToString()), (11, PlayerFacingEast), (16, GuardFacingEast));

        // Act
        var lines = Play(mod, new DemoStep(0, 0, 0, 500));

        // Assert
        Assert.That(lines, Has.Some.EqualTo("HOOK before 0 Spawn"));
        Assert.That(lines, Has.Some.EqualTo($"HOOK set {faces}"));
        Assert.That(lines.First(line => line.StartsWith("HOOK later ")), Does.StartWith($"HOOK later {faces} "));
        Assert.That(lines.Where(line => line.StartsWith("HOOK sight ")), Is.EqualTo(sees ? new[] { "HOOK sight Guard turned" } : []));
    }

    // Steers the guard by A* (pathto), keeps the player unhurt, and prints where the guard is twice a second
    private const string PathScript = """
        local told = false
        game.onchasedir(function(monster, target, mode)
          local way = monster:pathto(target)
          if not told and way then print("HOOK way " .. mode .. " " .. way) told = true end
          return way
        end)
        game.ondamage(function(victim) if victim.isplayer then return 0 end end)
        local due = 0
        game.ontick(function()
          if game.time() < due then return end
          due = game.time() + 35
          for _, guard in ipairs(game.actors("Guard")) do print("GUARD " .. guard.tilex .. " " .. guard.tiley) end
        end)
        """;

    [Test]
    public void A_Guard_Steered_By_Pathto_Goes_Round_A_Wall_To_The_Player()
    {
        // Arrange: a wall across the room at x 16 with a gap at its south end (y 34); the player
        // west of it shoots once, which the guard east of it hears
        (int, int)[] wall = [(16, 30), (16, 31), (16, 32), (16, 33)];
        var mod = WriteArena(PathScript, wall, (12, PlayerFacingEast), (20, GuardFacingWest));

        // Act
        var lines = Play(mod, new DemoStep(0, 0, 0, 20), new DemoStep(Attack, 0, 0, 10), new DemoStep(0, 0, 0, 700));

        // Assert: it chose its way by the path, through the gap, and came out on the player's side
        var guard = lines.Where(line => line.StartsWith("GUARD ")).Select(line => line.Split(' ')).Select(p => (X: int.Parse(p[1]), Y: int.Parse(p[2]))).ToList();
        Assert.That(lines, Has.Some.StartsWith("HOOK way chase "));
        Assert.That(guard, Has.Some.Matches<(int X, int Y)>(at => at.Y == 34 && at.X is >= 15 and <= 17), "it didn't go through the gap");
        Assert.That(guard, Has.Some.Matches<(int X, int Y)>(at => at.X < 16), "it never got past the wall");
    }

    // Sets the first enemy off after the player three seconds in (actor:alert), and prints what it came to
    private const string AlertScript = """
        game.onsight(function(monster, target) print("HOOK sight " .. monster.name .. " " .. (game.time() >= 210 and "told" or "early")) end)
        game.ondamage(function(victim) if victim.isplayer then return 0 end end)
        local done = false
        game.ontick(function()
          if done or game.time() < 210 then return end
          done = true
          local player = game.players()[1]
          for _, actor in ipairs(game.actors()) do
            if not actor.isplayer and actor.health > 0 then
              print("HOOK before " .. actor.state .. " " .. tostring(actor.alerted) .. " " .. tostring(actor:canhear()))
              local speed = actor.speed
              print("HOOK alert " .. tostring(actor:alert()) .. " " .. actor.state .. " " .. tostring(actor.alerted) .. " " .. tostring(actor.speed > speed))
              print("HOOK again " .. tostring(actor:alert()) .. " player " .. tostring(player:alert()) .. " " .. tostring(player.alerted))
              return
            end
          end
        end)
        """;

    [TestCase(GuardFacingEast, "Guard")]
    [TestCase(WaitingGuardFacingEast, "WaitingGuard")]      // in ambush
    public void An_Enemy_Told_Of_The_Player_By_A_Script_Goes_After_Them(int thing, string name)
    {
        // Arrange: a wall right across the room between them, so it never sees the player for itself
        (int, int)[] wall = [(14, 30), (14, 31), (14, 32), (14, 33), (14, 34)];
        var mod = WriteArena(AlertScript, wall, (11, PlayerFacingEast), (16, thing));

        // Act
        var lines = Play(mod, new DemoStep(0, 0, 0, 350));

        // Assert: once, and only an enemy
        Assert.That(lines, Is.EqualTo(new[]
        {
            "HOOK before Spawn false true", $"HOOK sight {name} told", "HOOK alert true Chase true true", "HOOK again false player false false",
        }));
    }

    [TestCase(16, false, false)]    // in plain sight of it, and quiet
    [TestCase(16, true, true)]      // heard
    [TestCase(12, false, true)]     // right beside it
    public void An_Enemy_Asleep_Hears_The_Player_But_Sees_Only_One_Beside_It(int x, bool shoots, bool wakes)
    {
        // Arrange: the player (facing away, so a shot only makes a noise) before a guard asleep facing them
        var mod = WriteArena((11, PlayerFacingWest), (x, SleepingGuardFacingWest));

        // Act
        var lines = Play(mod, new DemoStep(0, 0, 0, 100), new DemoStep(shoots ? Attack : (byte)0, 0, 0, 10), new DemoStep(0, 0, 0, 200));

        // Assert
        Assert.That(lines.Count(line => line.StartsWith("HOOK sight SleepingGuard")), Is.EqualTo(wakes ? 1 : 0));
    }

    [Test]
    public void A_Blind_Enemy_Cannot_Be_Told_Of_The_Player()
    {
        // Arrange
        var mod = WriteArena(AlertScript, (11, PlayerFacingEast), (16, BlindGuardFacingEast));

        // Act
        var lines = Play(mod, new DemoStep(0, 0, 0, 350));

        // Assert
        Assert.That(lines, Is.EqualTo(new[] { "HOOK before Spawn false true", "HOOK alert false Spawn false false", "HOOK again false player false false" }));
    }

    // Three seconds in, an unseen spot brings in a guard (actor:spawn), behind a wall from the player, and
    // sets it off a second later; it's followed from there, and as it dies
    private const string SpawnScript = """
        game.ondamage(function(victim) if victim.isplayer then return 0 end end)
        game.onkill(function(victim) print("HOOK kill " .. victim.name .. " " .. tostring(victim.alerted)) end)
        game.onactorspawn(function(actor) if actor.name == "Guard" or actor.name == "Smoke" then print("HOOK actorspawn " .. actor.name) end end)
        local guard, x, y, alerted, moved, dead
        game.ontick(function()
          if not guard and game.time() >= 210 then
            local spot = game.actors("SpawnSpot")[1]
            guard = spot:spawn("Guard")
            x, y = guard.x, guard.y
            print("HOOK guard " .. guard.state .. " " .. tostring(guard.health > 0) .. " " .. tostring(guard.speed > 0)
              .. " " .. tostring(x == spot.x and y == spot.y) .. " " .. guard.faction .. " " .. tostring(guard.alerted))
            local puff = spot:spawn("Smoke")
            print("HOOK smoke " .. puff.health .. " " .. puff.speed)
            local friend = game.players()[1]:spawn("Guard")
            print("HOOK friend " .. friend.faction)
            friend:remove()
            print("HOOK none " .. tostring(spot:spawn("NoSuchThing")))
          end
          if guard and not alerted and game.time() >= 280 then
            alerted = true
            print("HOOK alert " .. tostring(guard.x == x and guard.y == y) .. " " .. tostring(guard:alert()) .. " " .. guard.state .. " " .. tostring(guard.alerted))
          end
          if alerted and not moved and (guard.x ~= x or guard.y ~= y) then
            moved = true
            print("HOOK moved")
          end
          if moved and not dead and guard.state == "Death" then
            dead = true
            print("HOOK corpse " .. tostring(guard.health > 0) .. " " .. tostring(guard.alerted) .. " " .. tostring(guard:alert()))
          end
        end)
        """;

    [Test]
    public void An_Enemy_A_Script_Spawns_Is_Alive_And_No_Longer_Alerted_Once_Killed()
    {
        // Arrange: a wall right across the room between the player and the spot, so it never sees them
        (int, int)[] wall = [(14, 30), (14, 31), (14, 32), (14, 33), (14, 34)];
        var mod = WriteArena(SpawnScript, wall, (11, PlayerFacingEast), (18, SpawnSpot));

        // Act: killed by the cheat, which leaves its health as it was
        var (exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d", "wait 600; count; killall; wait 100; count; quit", Timeout,
            ["--warp", "MAP01", "--cheats"], mod);

        // Assert
        var log = string.Join(Environment.NewLine, output.TakeLast(40));
        TestContext.Out.WriteLine(log);
        Assert.That(exitCode, Is.Zero, log);
        Assert.That(output, Has.None.Contains("Exception").And.None.StartsWith("Script game."), log);
        Assert.That(output.Where(line => line.StartsWith("HOOK ")), Is.EqualTo(new[]
        {
            "HOOK guard Spawn true true true axis false", "HOOK smoke 0 0", "HOOK friend allies", "HOOK none nil",
            "HOOK actorspawn Guard", "HOOK actorspawn Smoke",
            "HOOK alert true true Chase true", "HOOK moved",
            "HOOK kill Guard false", "HOOK corpse true false false",
        }), log);
        Assert.That(output, Has.Some.EqualTo("Killed 1 enemies"), log);
    }

    /// <summary>
    /// A mod in the work folder: MAP01 as one room (x 10-22, y 30-34) with the things given along
    /// its middle row (y 32), at their x, and the hook script
    /// </summary>
    private string WriteArena(params (int X, int Thing)[] things) => WriteArena(HookScript, things);

    private string WriteArena(string script, params (int X, int Thing)[] things) => WriteArena(script, [], things);

    /// <param name="walls">Tiles of the room made walls</param>
    private string WriteArena(string script, (int X, int Y)[] walls, params (int X, int Thing)[] things)
    {
        var mod = Path.Combine(_workFolder, "arena");
        Directory.CreateDirectory(Path.Combine(mod, "maps"));
        Directory.CreateDirectory(Path.Combine(mod, "mapdefs"));
        Directory.CreateDirectory(Path.Combine(mod, "actordefs"));
        Directory.CreateDirectory(Path.Combine(mod, "scripts"));

        var map = MapFiles.NewMap("Arena", wall: 1, floor: 1);
        for (int y = 30; y <= 34; y++)
            for (int x = 10; x <= 22; x++)
                map.MapData[0][y * 64 + x] = 108;       // area 1
        foreach (var (x, y) in walls)
            map.MapData[0][y * 64 + x] = 1;
        foreach (var (x, thing) in things)
            map.MapData[1][32 * 64 + x] = (ushort)thing;
        File.WriteAllBytes(Path.Combine(mod, "maps", "MAP01.wad"), EcWolfMapLoader.Save(map, "MAP01"));

        File.WriteAllText(Path.Combine(mod, "modinfo.yaml"), "name: Arena\nversion: \"1\"\ngame-packs: [wolf3d]\n");
        File.WriteAllText(Path.Combine(mod, "actordefs", "tough.yaml"), """
            ToughGuard:
              parent: Guard
              properties:
                health: 30000
            WaitingGuard: { parent: Guard, flags: [AMBUSH] }
            BlindGuard: { parent: Guard, flags: [BLIND] }
            SpawnSpot: { states: { Spawn: [TNT1 A -1] } }
            SleepingGuard:
              parent: Guard
              states:
                Spawn: [{ sprite: GARD, frames: [A], tics-per-frame: -1, think: T_Sleep }]
            """);
        File.WriteAllText(Path.Combine(mod, "mapdefs", "arena.yaml"), $$"""
            things:
              {{ToughGuardFacingWest}}: { class: ToughGuard, angles: 180 }
              {{WaitingGuardFacingEast}}: { class: WaitingGuard, angles: 0 }
              {{BlindGuardFacingEast}}: { class: BlindGuard, angles: 0 }
              {{SleepingGuardFacingWest}}: { class: SleepingGuard, angles: 180 }
              {{SpawnSpot}}: { class: SpawnSpot }
            """);
        File.WriteAllText(Path.Combine(mod, "scripts", "hooks.lua"), script);
        return mod;
    }

    // Plays the steps on MAP01 with the mod: the HOOK and HEALTH lines the script printed
    private List<string> Play(string mod, params DemoStep[] steps)
    {
        var demos = Directory.CreateDirectory(Path.Combine(_workFolder, "demos")).FullName;
        File.WriteAllBytes(Path.Combine(demos, "DEMO1.dmo"), ScriptedDemo(0, steps));

        var (exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d", "demotest 1; quit", Timeout, mod);
        var log = string.Join(Environment.NewLine, output.TakeLast(30));
        Assert.That(exitCode, Is.Zero, log);
        Assert.That(output, Has.None.Contains("Exception").And.None.StartsWith("Script game."), log);     // no hook errors

        var lines = output.Where(line => line.StartsWith("HOOK ") || line.StartsWith("HEALTH ") || line.StartsWith("GUARD ")).ToList();
        Assert.That(lines, Is.Not.Empty, log);
        foreach (var line in lines)
            TestContext.Out.WriteLine(line);
        return lines;
    }
}
