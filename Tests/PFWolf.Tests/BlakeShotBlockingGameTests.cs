using System.Globalization;
using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Blake Stone's enemy shots in a crowd, as bstone's ProjectileTryMove: a shot that checks
/// (BURSTONSOLIDS, bstone's FL_PROJ_CHECK_TRANSPARENT) bursts harmlessly on a solid thing of its
/// own side in its way, a guard or a crate, but flies through the aliens (PROJECTILETRANSPARENT,
/// bstone's FL_PROJ_TRANSPARENT). Headless on Planet Strike floor 1 (MAP02), in the corridor west
/// of the secret wall (row 58, x 4-9): a small canister alien pinned (speed 0) at 4,58 spits east
/// at Blake at 9,58, past whatever stands pinned at 6,58. Needs the Planet Strike data files.
/// </summary>
[Category("GameData")]
public class BlakeShotBlockingGameTests
{
    [Test]
    public void Spit_Bursts_On_A_Guard_In_The_Way_And_Leaves_It_Unhurt()
    {
        var output = Play("god", "RentACop");

        var flight = SpitFlight(output);
        Assert.That(flight.Max(), Is.LessThan(6.5), "never got past the guard at 6,58: " + Log(output));
        Assert.That(Health(output, "AFTER", "RentACop"), Is.EqualTo(Health(output, "BEFORE", "RentACop")), "the guard wasn't hurt");
    }

    [Test]
    public void Spit_Bursts_On_A_Crate_In_The_Way_And_Blake_Behind_It_Is_Not_Hurt()
    {
        var output = Play("wait 1", "BlakeCrate");

        var flight = SpitFlight(output);
        Assert.That(flight.Max(), Is.LessThan(6.5), "never got past the crate at 6,58: " + Log(output));
        var health = output.Where(line => line.StartsWith("BLAKE")).Select(line => int.Parse(Regex.Split(line, @"\s+")[1])).ToList();
        Assert.That(health, Is.Not.Empty, Log(output));
        Assert.That(health.Min(), Is.EqualTo(100), "Blake wasn't hurt: " + Log(output));
    }

    [Test]
    public void Spit_Flies_Through_Another_Alien()
    {
        var output = Play("god", "GeneticGuard");

        var flight = SpitFlight(output);
        Assert.That(flight.Max(), Is.GreaterThan(7.5), "flew on past the alien at 6,58: " + Log(output));
        Assert.That(Health(output, "AFTER", "GeneticGuard"), Is.EqualTo(Health(output, "BEFORE", "GeneticGuard")), "the alien wasn't hurt");
    }

    // Act: the in-between thing at 6,58 and the alien at 4,58, both pinned; Blake at 9,58 facing
    // west. The alien spits at Blake every 40 tics (actor:spawnprojectile aimed, as its
    // A_FireProjectile: its shot, on its side), headless as nothing's drawn for it to notice him
    // by; each tic the spit's x is logged, and at the end the least health Blake had
    private static List<string> Play(string god, string between)
    {
        return Run($"wait 5; {god}; tp 9 58 180; wait 2; summon {between} 0 6 58; summon ScanAlien 0 4 58; "
            + $"lua for _, c in ipairs({{'{between}', 'ScanAlien'}}) do for _, a in ipairs(game.actors(c)) do a.speed = 0 end end; "
            + "wait 2; echo BEFORE; actors " + between + "; "
            // (no ; inside the Lua: --exec splits commands on it)
            + "lua n = 0 low = 1000 game.ontick(function(t) n = n + 1 "
            + "if n % 40 == 1 then for _, a in ipairs(game.actors('ScanAlien')) do a:spawnprojectile('ScanSpit', 0, 'aim') end end "
            + "for _, s in ipairs(game.actors('ScanSpit')) do print('SPIT', s.x, s.state) end "
            + "if game.players()[1].health < low then low = game.players()[1].health end end); "
            + "wait 400; echo AFTER; actors " + between + "; lua print('BLAKE', low); quit");
    }

    // The spit's x each tic it was flying (not bursting)
    private static List<double> SpitFlight(List<string> output)
    {
        var flight = output.Where(line => line.StartsWith("SPIT"))
            .Select(line => Regex.Split(line, @"\s+"))
            .Where(parts => parts.Length < 3 || parts[2] != "Death")
            .Select(parts => double.Parse(parts[1], CultureInfo.InvariantCulture)).ToList();
        Assert.That(flight, Is.Not.Empty, "the alien spat: " + Log(output));
        return flight;
    }

    // The summoned thing's health as `actors` listed it after the marker line
    private static int Health(IEnumerable<string> output, string marker, string cls)
    {
        var line = output.SkipWhile(l => l != marker).Skip(1).FirstOrDefault(l => l.StartsWith(cls + " at 6,58"));
        Assert.That(line, Is.Not.Null, $"no {cls} at 6,58 after {marker}: " + Log(output));
        return int.Parse(Regex.Match(line!, @"hp (-?\d+)").Groups[1].Value);
    }

    private static List<string> Run(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-shotblock-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "planetstrike");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "planetstrike", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", "4", "--cheats"]);
            TestContext.Out.WriteLine(Log(output));
            Assert.That(exitCode, Is.Zero, Log(output));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
