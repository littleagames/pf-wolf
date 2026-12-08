using System.Text.RegularExpressions;

namespace PFWolf.Tests;

/// <summary>
/// Aliens of Gold's projection generators, as bstone's: blasts don't hurt them (`blast.immune`:
/// ExplodeFill's rotating_cubeobj case breaks out in Aliens of Gold), but a grenade that hits one
/// still does (its A_Missile hit, bstone's GR_DAMAGE before the blast). Headless on Aliens of Gold
/// floor 1 (MAP02), along row 54 west of the player's start. Needs the Aliens of Gold data files.
/// </summary>
[Category("GameData")]
public class BlakeGeneratorBlastGameTests
{
    [Test]
    public void A_Crates_Blast_Beside_A_Generator_Leaves_It_Be()
    {
        // Act: a crate at 34,54 blown up beside a generator at 35,54
        var output = Play("wait 5; killall; god; tp 38 54 180; wait 2; "
            + "summon ProjectionGenerator 0 35 54; summon BlakeCrate 0 34 54; wait 2; echo BEFORE; actors ProjectionGenerator; "
            + "lua for _, c in ipairs(game.actors('BlakeCrate')) do if c.tilex == 34 then c:jump('Death') end end; "
            + "wait 120; echo AFTER; actors ProjectionGenerator; actors BlakeCrate; quit");

        // Assert: the crate went up (it's no longer whole), and the generator's health is what it was
        Assert.That(output.SkipWhile(line => line != "AFTER").Any(line => line.StartsWith("BlakeCrate at 34,54") && line.Contains("state Spawn")),
            Is.False, "the crate blew up: " + Log(output));
        Assert.That(GeneratorHealth(output, "AFTER"), Is.EqualTo(GeneratorHealth(output, "BEFORE")), Log(output));
    }

    [Test]
    public void A_Grenade_That_Hits_A_Generator_Hurts_It()
    {
        // Act: with the plasma discharge unit in hand, a grenade summoned at 33,54 (summoned
        // missiles fly east) into a generator at 35,54
        var output = Play("wait 5; killall; god; give PlasmaDischargeUnit; tp 38 54 180; wait 2; "
            + "summon ProjectionGenerator 0 35 54; wait 2; echo BEFORE; actors ProjectionGenerator; "
            + "summon PlasmaGrenade 0 33 54; wait 30; echo AFTER; actors ProjectionGenerator; quit");

        // Assert: its hit took some of the generator's health
        Assert.That(GeneratorHealth(output, "AFTER"), Is.LessThan(GeneratorHealth(output, "BEFORE")), Log(output));
    }

    private static List<string> Play(string commands)
    {
        var workFolder = Path.Combine(Path.GetTempPath(), "pfwolf-generator-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workFolder);
        try
        {
            HeadlessGame.PrepareFolder(workFolder, "blake-aog");
            var (exitCode, output) = HeadlessGame.Run(workFolder, "blake", commands,
                TimeSpan.FromMinutes(2), extraArgs: ["--warp", "MAP02", "--skill", "3", "--cheats"]);
            TestContext.Out.WriteLine(Log(output));
            Assert.That(exitCode, Is.Zero, Log(output));
            return output;
        }
        finally
        {
            try { Directory.Delete(workFolder, recursive: true); } catch (IOException) { }
        }
    }

    // The summoned generator's health as `actors ProjectionGenerator` listed it after the marker line
    private static int GeneratorHealth(IEnumerable<string> output, string marker)
    {
        var line = output.SkipWhile(l => l != marker).Skip(1)
            .FirstOrDefault(l => l.StartsWith("ProjectionGenerator at 35,54"));
        Assert.That(line, Is.Not.Null, $"no generator at 35,54 after {marker}");
        return int.Parse(Regex.Match(line!, @"hp (-?\d+)").Groups[1].Value);
    }

    private static string Log(IEnumerable<string> output) => string.Join(Environment.NewLine, output);
}
