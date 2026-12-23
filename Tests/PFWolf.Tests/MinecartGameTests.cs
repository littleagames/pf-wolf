using System.Globalization;
using static PFWolf.Tests.HeadlessGame;

namespace PFWolf.Tests;

/// <summary>
/// The minecart demo (examples/mods/minecart-demo) in play (Wolf3D): an enemy with T_Path on every
/// state's frames keeps to its track of patrol arrows, at its speed, whatever state it's in. A
/// probe mod prints each cart each tic. Needs Wolf3D's data files, as DemoRegressionTests does.
/// </summary>
[Category("GameData")]
public class MinecartGameTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    // The demo's MinecartGuard speed, 2048/65536 tile a tic
    private const double TilesATic = 2048 / 65536.0;

    // The layout's top-left corner on the map (make-minecart-demo.ps1)
    private const int Left = 17, Top = 22;

    private string _workFolder = "";

    [SetUp]
    public void SetUp()
    {
        _workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-minecart-" + Guid.NewGuid().ToString("N"));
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

    [Test]
    public void Left_Alone_A_Cart_Goes_Round_And_Round()
    {
        // Act: the player stays in the start room, behind its door, for longer than a lap takes
        // (78 tiles, 2496 tics). As a demo, which plays as fast as it can: 725 frames of 4 tics
        var demos = Directory.CreateDirectory(Path.Combine(_workFolder, "demos")).FullName;
        File.WriteAllBytes(Path.Combine(demos, "DEMO1.dmo"), ScriptedDemo(0, new DemoStep(0, 0, 0, 725)));
        var carts = Play("", "demotest 1; quit");

        // Assert: both start on their sidings and never stop; each is back where it was a lap ago
        Assert.That(carts, Has.Count.EqualTo(2));
        foreach (var cart in carts)
        {
            AssertRolls(cart);
            var early = cart.First(s => s.Time >= cart[0].Time + 200);
            Assert.That(cart.Where(s => s.Time > early.Time + 2400),
                Has.Some.Matches<Spot>(s => Math.Abs(s.X - early.X) + Math.Abs(s.Y - early.Y) < 0.1), "round again");
        }
    }

    [Test]
    public void It_Rolls_On_While_It_Fires_Flinches_And_Dies()
    {
        // Act: the player (not hurt by anything) in the middle of the cavern; every 200 tics each
        // cart is sent to its Pain state, as a shot that doesn't kill it would, and at 900 killed
        var carts = Play("""
            local nextpain = 200
            game.ondamage(function(victim) if victim.isplayer then return 0 end end)
            game.ontick(function()
              if game.time() >= nextpain and game.time() < 900 then
                nextpain = nextpain + 200
                for _, cart in ipairs(game.actors("MinecartGuard")) do cart:jump("Pain") end
              end
            end)
            """, "wait 2; tp 31 29; wait 900; killall; wait 200; quit");

        // Assert
        foreach (var cart in carts)
        {
            var alive = cart.TakeWhile(s => s.State != "Death").ToList();
            var states = alive.Select(s => s.State).Distinct().ToList();
            TestContext.Out.WriteLine(string.Join(", ", states));
            Assert.That(states, Is.SupersetOf(new[] { "Path", "Fire", "Pain" }));
            AssertRolls(alive);

            // Dead, it runs on for its Death frames' 94 tics without jumping back, then at most a
            // tile's 32 to the middle of one, and stays put there
            var dead = cart.Skip(alive.Count).ToList();
            Assert.That(dead, Is.Not.Empty, "killed");
            AssertRolls(dead.Where(s => s.Time < dead[0].Time + 85).ToList());
            var rest = dead.Where(s => s.Time > dead[0].Time + 140).ToList();
            Assert.That(rest, Is.Not.Empty);
            Assert.That(rest.Select(s => (s.X, s.Y)).Distinct().Count(), Is.EqualTo(1), "stopped");
            AssertWreck(rest[^1]);
        }
    }

    [Test]
    public void Held_Up_By_The_Player_It_Goes_On_When_They_Leave()
    {
        // Act: the player stands on the track (at 11, 3 of the layout) for longer than the first cart
        // takes to get there, then goes back to the start room
        var carts = Play("game.ondamage(function(victim) if victim.isplayer then return 0 end end)",
            $"wait 2; tp {Left + 11} {Top + 3}; wait 500; tp {Left + 14} {Top + 16}; wait 400; quit");

        // Assert: one waited right beside them, and both are rolling at the end
        Assert.That(carts.Any(cart => cart.Zip(cart.Skip(70)).Any(p => p.First.X == p.Second.X && p.First.Y == p.Second.Y)), "one was held up");
        foreach (var cart in carts)
            AssertRolls(cart.Where(s => s.Time > cart[^1].Time - 350).ToList());
    }

    [Test]
    public void A_Dead_Cart_Is_In_The_Way_Where_It_Stops()
    {
        // Act: the player kills the first cart on the north straight (any hit does, and from
        // under 4 tiles off a shot never misses), and gets off
        // the track before it has run down; once it's stopped they walk into it from the east, then
        // go back to the start room, and the other cart comes round behind it
        var carts = Play("""
            game.ondamage(function(victim) return victim.isplayer and 0 or 999 end)
            """, $"wait 2; tp {Left + 8} {Top + 2} 180; wait 40; press attack 10; wait 20; tp {Left + 8} {Top + 9}; wait 120; "
            + $"tp {Left + 10} {Top + 2} 180; lua for i = 1, 20 do game.players()[1]:move(-0.2, 0) end; wait 2; "
            + "lua print('ME ' .. game.players()[1].x); "
            + $"tp {Left + 14} {Top + 16}; wait 1700; quit", out var output);

        // Assert: it ran on past where it was killed, and stayed where it stopped
        var dead = carts.Single(cart => cart[^1].State == "Wreck");
        var wreck = dead[^1];
        var killed = dead.First(s => s.State == "Death");
        Assert.That(wreck.X - killed.X, Is.GreaterThan(2), "it ran on");
        AssertWreck(wreck);

        // The player got up to it, not through it
        double me = Number(output.Single(line => line.StartsWith("ME "))[3..]);
        Assert.That(me - wreck.X, Is.InRange(0.9, 1.3), $"the player at {me}, the wreck at {wreck.X}");

        // The other cart got right up behind it, the tiles it had run over clear, and no further
        var other = carts.Single(cart => cart[^1].State != "Wreck");
        Assert.That(other[^1].Y, Is.EqualTo(wreck.Y).Within(0.01), $"{other[^1]}");
        Assert.That(wreck.X - other[^1].X, Is.EqualTo(1).Within(0.01), $"{other[^1]} behind {wreck}");
    }

    [Test]
    public void A_Cart_Close_Behind_One_Thats_Killed_Never_Runs_Into_It()
    {
        // Act: the player holds up one cart till the other's right behind it, then gets out of the
        // way further up the track, shoots the one in front as they roll on, and leaves
        var carts = Play("""
            game.ondamage(function(victim) return victim.isplayer and 0 or 999 end)
            """, $"wait 2; tp {Left + 11} {Top + 3}; wait 1500; tp {Left + 11} {Top + 5} 90; wait 45; press attack 10; wait 15; "
            + $"tp {Left + 14} {Top + 16}; wait 400; quit");

        // Assert
        var front = carts.Single(cart => cart[^1].State == "Wreck");
        var behind = carts.Single(cart => cart[^1].State != "Wreck");
        AssertWreck(front[^1]);
        var gaps = front.Zip(behind).SkipWhile(p => p.First.State is not ("Death" or "Wreck"))
            .Select(p => Math.Abs(p.First.X - p.Second.X) + Math.Abs(p.First.Y - p.Second.Y)).ToList();
        TestContext.Out.WriteLine($"gap {gaps.Min()} at the least, killed at {front.First(s => s.State == "Death")}");
        Assert.That(gaps[^1], Is.EqualTo(1).Within(0.01), $"right behind it: {behind[^1]}, {front[^1]}");
        // A tile apart, give or take a frame's roll (4 tics at most here): they set off a frame apart
        Assert.That(gaps.Min(), Is.GreaterThan(1 - 4.5 * TilesATic), "never into it");
    }

    // Stopped in the middle of a tile
    private static void AssertWreck(Spot wreck)
    {
        Assert.That(wreck.State, Is.EqualTo("Wreck"));
        Assert.That((wreck.X % 1, wreck.Y % 1), Is.EqualTo((0.5, 0.5)), $"{wreck}");
    }

    private readonly record struct Spot(int Time, int Tics, double X, double Y, string State);

    // On the track all the way (one of a tile's two coordinates is its middle), covering its speed
    // every frame: never stopping, jumping or cutting a corner
    private static void AssertRolls(List<Spot> cart)
    {
        Assert.That(cart, Has.Count.GreaterThan(10));
        foreach (var (a, b) in cart.Zip(cart.Skip(1)))
        {
            double went = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y);
            Assert.That(went, Is.EqualTo(TilesATic * b.Tics).Within(0.002), $"{a} to {b}");
            Assert.That(Math.Min(Math.Abs(b.X % 1 - 0.5), Math.Abs(b.Y % 1 - 0.5)), Is.LessThan(0.002), $"on the rails: {b}");
        }
    }

    // Plays the demo's level with a script of the test's, by those console commands; each cart's
    // spots, frame by frame
    private List<List<Spot>> Play(string lua, string commands) => Play(lua, commands, out _);

    private List<List<Spot>> Play(string lua, string commands, out List<string> output)
    {
        var probe = Path.Combine(_workFolder, "probe");
        Directory.CreateDirectory(Path.Combine(probe, "scripts"));
        File.WriteAllText(Path.Combine(probe, "modinfo.yaml"), "name: Probe\nversion: \"1\"\ngame-packs: [wolf3d]\n");
        File.WriteAllText(Path.Combine(probe, "scripts", "probe.lua"), lua + """

            game.ontick(function(tics)
              for i, cart in ipairs(game.actors("MinecartGuard")) do
                print(string.format("CART %d %d %d %.6f %.6f %s", i, game.time(), tics, cart.x, cart.y, cart.state))
              end
            end)
            """);

        (int exitCode, output) = HeadlessGame.Run(_workFolder, "wolf3d", commands, Timeout,
            ["--warp", "MAP01", "--cheats"], Path.Combine(TestPaths.RepoRoot(), "examples", "mods", "minecart-demo"), probe);

        var log = string.Join(Environment.NewLine, output.Where(line => !line.StartsWith("CART ")).TakeLast(30));
        Assert.That(exitCode, Is.Zero, log);
        Assert.That(output, Has.None.Contains("Exception").And.None.Contains("left out").And.None.Contains("switched off")
            .And.None.Contains("MinecartGuard'"), log);

        var carts = output.Where(line => line.StartsWith("CART ")).Select(line => line.Split(' '))
            .GroupBy(p => p[1], p => new Spot(int.Parse(p[2], CultureInfo.InvariantCulture), int.Parse(p[3], CultureInfo.InvariantCulture), Number(p[4]), Number(p[5]), p[6]))
            .Select(g => g.ToList()).ToList();
        Assert.That(carts, Is.Not.Empty, log);
        foreach (var cart in carts)
            TestContext.Out.WriteLine($"{cart[0]} .. {cart[^1]}");
        return carts;
    }

    private static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
}
